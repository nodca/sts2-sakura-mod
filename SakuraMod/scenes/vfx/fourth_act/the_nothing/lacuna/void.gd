extends Node2D
# Paints pieces of her sphere: wipe(), any number of balls and strokes, done(). Her rig and
# her impact scenes share it, so the ball that arrives is the hole that opens.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const VOID := preload("void.gdshader")
const DRAIN := preload("drain.gdshader")
const STRIP := preload("strip.gdshader")
# Radii at which her balls arrive, and of the holes they open.
const HEAVY_BALL := 58.0
const HEAVY_HOLE := 158.0
const LIGHT_BALL := 25.0
const LIGHT_HOLE := 74.0
const LAST_BALL := 36.0
const LAST_HOLE := 112.0
# The crack Destruction opens on its target before the blow.
const SEED := 20.0
# The drained circle 无 closes round its target.
const SEAL := 172.0
# The strip 削弱 winds round its target: half width and height of a loop, slack and tight,
# and how many loops of how many points.
const COIL_SLACK := Vector2(160, 34)
const COIL_TIGHT := Vector2(92, 20)
const COIL_TURNS := 2.6
const COIL_POINTS := 72
const STRIP_WIDTH := 42.0
# Where they open, from the target's centre: chest height, where the figure is. Batter's
# shots go round the three and its last to the heavy one's place.
const CHEST := Vector2(-2, -66)
const WOUNDS: Array[Vector2] = [Vector2(-34, -98), Vector2(46, -52), Vector2(-44, -40)]

static var quad: ArrayMesh
var balls: Array[MeshInstance2D] = []
var used := 0
var clock := 0.0
var brush := Brush.new()
var strips := Brush.new()
# The drained circle and the copy of the screen it repaints; made when first needed.
var drained: MeshInstance2D
var screen: BackBufferCopy
var draining := false


func _init():
	brush.tint = {&"edge": Color(0.95, 0.99, 1.0), &"ice": Color(0.66, 0.92, 1.0),
		&"cyan": Color(0.25, 0.55, 0.98), &"deep": Color(0.06, 0.12, 0.32)}
	strips.ink = STRIP
	strips.samples = 110
	strips.tint = brush.tint
	add_child(strips)
	add_child(brush)


func wipe(time: float):
	clock = time
	used = 0
	draining = false
	brush.wipe(time)
	strips.wipe(time)


func done():
	for i in range(used, balls.size()):
		balls[i].hide()
	if drained != null:
		drained.visible = draining
		screen.visible = draining
	brush.done()
	strips.done()


# `heading` is where the ball is going.
func ball(at: Vector2, radius: float, heading := Vector2.LEFT, tail := 0.0, closing := 0.0, flare := 0.0, alpha := 1.0):
	if radius < 1.0 or alpha <= 0.01 or closing >= 1.0:
		return
	if used == balls.size():
		var node := MeshInstance2D.new()
		node.mesh = unit_quad()
		node.material = ShaderMaterial.new()
		node.material.shader = VOID
		node.material.set_shader_parameter("seed", used * 1.7)
		add_child(node)
		balls.append(node)
	var shown := balls[used]
	used += 1
	var half := radius * (1.3 + 1.3 * tail) + 60.0
	shown.show()
	shown.position = at
	shown.rotation = heading.angle() - PI
	shown.scale = Vector2.ONE * half
	var paint: ShaderMaterial = shown.material
	paint.set_shader_parameter("radius_px", radius)
	paint.set_shader_parameter("half_px", half)
	paint.set_shader_parameter("flow", clock)
	paint.set_shader_parameter("tail", tail)
	paint.set_shader_parameter("closing", closing)
	paint.set_shader_parameter("flare", flare)
	paint.set_shader_parameter("alpha", alpha)


# The wall gone out over the room: colour is gone within `radius` of `at`. One at a time.
func drain(at: Vector2, radius: float, strength: float, flare := 0.0, torn := 0.0):
	if radius < 2.0 or maxf(strength, flare) <= 0.01:
		return
	if drained == null:
		# Her sphere has already read the screen in this frame; read it again.
		screen = BackBufferCopy.new()
		screen.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
		drained = MeshInstance2D.new()
		drained.mesh = unit_quad()
		drained.material = ShaderMaterial.new()
		drained.material.shader = DRAIN
		add_child(screen)
		add_child(drained)
		move_child(screen, 0)
		move_child(drained, 1)
	draining = true
	var half := radius * (1.0 + 0.35 * torn) + 90.0
	drained.position = at
	drained.scale = Vector2.ONE * half
	var paint: ShaderMaterial = drained.material
	paint.set_shader_parameter("radius_px", radius)
	paint.set_shader_parameter("half_px", half)
	paint.set_shader_parameter("flow", clock)
	paint.set_shader_parameter("strength", strength)
	paint.set_shader_parameter("flare", flare)
	paint.set_shader_parameter("torn", torn)


# A piece of the wall along `path`, its outer edge on the path's left. `gone` eats it from
# the tail, `head` is how much of it is there; `depth` hides what is behind the figure.
func strip(path: PackedVector2Array, half_width: float, alpha := 1.0, gone := 0.0, depth := PackedFloat32Array(), head := 1.0):
	strips.stroke(path, gone, head, half_width, alpha, 0.5, 0.1 + 0.5 * gone, 0.0, 1.0, depth, 0.0 if depth.is_empty() else 1.0)


# The strip wound round a target at this node's origin; `grip` 0 is slack, 1 tight.
func wind(grip: float, alpha := 1.0, gone := 0.0):
	var path := PackedVector2Array()
	var depth := PackedFloat32Array()
	for i in COIL_POINTS:
		var at := coil(i / (COIL_POINTS - 1.0), grip)
		path.append(Vector2(at.x, at.y))
		depth.append(at.z)
	strip(path, STRIP_WIDTH * (1.0 - 0.2 * grip), alpha, gone, depth)


# A point of that winding, from its foot (0) to its head (1); z > 0 is in front.
static func coil(s: float, grip: float) -> Vector3:
	var turn := PI * 0.15 + s * COIL_TURNS * TAU
	var size := COIL_SLACK.lerp(COIL_TIGHT, grip)
	var rise := lerpf(lerpf(80.0, 50.0, grip), lerpf(-88.0, -58.0, grip), s)
	return Vector3(CHEST.x + cos(turn) * size.x, CHEST.y + rise + sin(turn) * size.y - cos(turn) * size.x * 0.24, sin(turn) - 0.03)


static func unit_quad() -> ArrayMesh:
	if quad == null:
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = PackedVector2Array([Vector2(-1, -1), Vector2(1, -1), Vector2(-1, 1), Vector2(1, 1)])
		arrays[Mesh.ARRAY_TEX_UV] = PackedVector2Array([Vector2(0, 0), Vector2(1, 0), Vector2(0, 1), Vector2(1, 1)])
		quad = ArrayMesh.new()
		quad.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLE_STRIP, arrays)
	return quad


# A thin broken stroke bowed across `heading`: air pressed ahead of a hand.
func press(at: Vector2, heading: Vector2, span: float, bow: float, half_width: float, alpha: float):
	var side := heading.orthogonal() * span
	brush.stroke(Brush.curve(at - side - heading * bow, at + heading * bow, at + side - heading * bow),
		0.0, 1.0, half_width, alpha, 0.5, 0.25)


# Strokes drawn into a point, `t` 0 to 1, turning as they fall in.
func draw_in(at: Vector2, t: float, inner: float, outer: float, count: int, half_width: float, sweep := 0.7):
	for i in count:
		var u := t * 1.5 - 0.5 * fposmod(i * 0.618, 1.0)
		if u <= 0.0 or u >= 1.0:
			continue
		var angle := i * TAU / count + 0.4 * sin(i * 2.1)
		var far := outer * (0.8 + 0.2 * absf(sin(i * 3.7)))
		var path := PackedVector2Array()
		for k in 13:
			var s := k / 12.0
			path.append(at + Vector2.from_angle(angle + sweep * s * s) * lerpf(far, inner, s))
		var run := u * u
		brush.stroke(path, run * 1.7 - 0.7, run * 1.7, half_width, sin(u * PI), 0.75, 0.6)
