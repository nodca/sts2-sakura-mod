extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Firey's fire as it curls round her wings on the card: ink, then three flat washes, from charred tips to a
# pale heart. Everything lit in one burn() melts into a single flame. No glow or smoke sprites.
# The tongues are bent and coloured in flame.gdshader; which holds the same colours as the ones below.

const PAPER := Color("fff7d6")
const GOLD := Color("ffcb3d")
const ORANGE := Color("f8701a")
const LINE := Color("45100b")
const EDGE := 2.6
const CUTS := 24
# Per instance: a 2D transform, a colour and the custom data.
const FLOATS := 16
const EVERYWHERE := Rect2(-4000, -4000, 8000, 8000)
# Her thrown feathers.
const LONG := 146.0
# Where her feathers stick in the deck about a target's feet, and which way each points.
const PLANTS := [Vector2(-104, 6), Vector2(18, 34), Vector2(116, -2)]
const LEANS := [2.22, 1.95, 2.36]

static var strip_: ArrayMesh
var licks := PackedFloat32Array()
var fires: Array[MultiMesh] = []
var used := 0


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


func _init():
	material = ShaderMaterial.new()
	material.shader = preload("flame.gdshader")
	# The shader moves every vertex, so the engine cannot tell what is on the screen.
	RenderingServer.canvas_item_set_custom_rect(get_canvas_item(), true, EVERYWHERE)


# The strip all tongues are bent from: how far along, and which side (2 is the soft fringe).
static func strip() -> ArrayMesh:
	if strip_ == null:
		var points := PackedVector2Array()
		var triangles := PackedInt32Array()
		for k in CUTS + 1:
			for side in [-2.0, -1.0, 1.0, 2.0]:
				points.append(Vector2(float(k) / CUTS, side))
			if k > 0:
				for c in 3:
					var b := k * 4 + c
					triangles.append_array([b - 4, b - 3, b, b - 3, b + 1, b])
		var arrays := []
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX] = points
		arrays[Mesh.ARRAY_INDEX] = triangles
		strip_ = ArrayMesh.new()
		strip_.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return strip_


func wipe():
	super.wipe()
	used = 0


# One lick of flame. `hook` curls its tip, to the left of its way when negative; `sway` is a running phase.
func tongue(foot: Vector2, way: Vector2, long_: float, wide: float, hook: float, sway := 0.0, barbed := true):
	if long_ < 5.0 or wide < 0.8:
		return
	licks.append_array([way.x, -way.y, 0.0, foot.x, way.y, way.x, 0.0, foot.y, 0.0, 0.0, 0.0, 1.0, long_, wide, hook, fposmod(sway, TAU)])
	if barbed and long_ > 34.0:
		# The smaller lick that leaves it a third of the way, on the outside of the curl.
		var off := hook * -0.156 + 0.023 * sin(1.67 - sway)
		var turn := -signf(hook if hook != 0.0 else 1.0)
		tongue(foot + (way * 0.333 + Vector2(-way.y, way.x) * off) * long_, way.rotated(turn * 0.62), long_ * 0.46, wide * 0.56, -hook * 0.9, sway + 1.7, false)


func ember(at: Vector2, radius: float):
	if radius > 1.0:
		licks.append_array([1.0, 0.0, 0.0, at.x, 0.0, 1.0, 0.0, at.y, 0.0, 0.0, 0.0, 1.0, 0.0, radius, 0.0, 0.0])


# A drop of fire torn off a flame.
func fleck(at: Vector2, way: Vector2, size: float, sway := 0.0):
	tongue(at - way * size * 0.5, way, size, size * 0.24, 0.5 * sin(sway), sway, false)


# A body of fire: a few broad tongues out of one foot, the middle one tallest. `salt` tells one from another.
func blaze(foot: Vector2, way: Vector2, tall: float, broad: float, salt: int, sway: float, curl := 1.0):
	if tall < 8.0:
		return
	for i in 5:
		var x := (i - 2.0) / 2.0 + 0.3 * (chance(salt * 5 + i, 1.0) - 0.5)
		var beat := 0.84 + 0.16 * sin(sway * lerpf(0.8, 1.3, chance(salt * 5 + i, 2.0)) + i * 2.3 + salt)
		var long_ := tall * (1.0 - 0.62 * absf(x)) * lerpf(0.75, 1.1, chance(salt * 5 + i, 3.0)) * beat
		var hook := curl * lerpf(0.35, 0.95, chance(salt * 5 + i, 4.0)) * (1.0 if chance(salt * 5 + i, 5.0) + 0.35 * x > 0.5 else -1.0)
		tongue(foot + way.orthogonal() * -x * broad * 0.62, way.rotated(x * 0.24), long_, broad * lerpf(0.40, 0.54, chance(salt * 5 + i, 6.0)), hook, sway + i * 1.3, i % 2 == 0)


# Paint all that was lit since the last time, one wash over all of it before the next.
func burn():
	if licks.is_empty():
		return
	var many := licks.size() / FLOATS
	var buffer := licks.duplicate()
	for wash in [1, 2, 3]:
		for i in many:
			licks[i * FLOATS + 8] = wash / 4.0
		buffer.append_array(licks)
	licks.clear()
	if used == fires.size():
		var made := MultiMesh.new()
		made.use_colors = true
		made.use_custom_data = true
		made.mesh = strip()
		made.custom_aabb = AABB(Vector3(EVERYWHERE.position.x, EVERYWHERE.position.y, -1), Vector3(EVERYWHERE.size.x, EVERYWHERE.size.y, 2))
		fires.append(made)
	var fire := fires[used]
	used += 1
	if fire.instance_count < many * 4:
		fire.instance_count = many * 4 + 32
	buffer.resize(fire.instance_count * FLOATS)
	fire.buffer = buffer
	fire.visible_instance_count = many * 4
	shapes.append([fire])


# One of her feathers, thrown quill first. `at` is the point of the quill, `burnt` how much of it is gone.
func feather(at: Vector2, way: Vector2, long_: float, burnt := 0.0):
	var side := way.orthogonal()
	var left := 1.0 - burnt
	for wash in 3:
		var points := PackedVector2Array()
		var colors := PackedColorArray()
		var triangles := PackedInt32Array()
		for k in 13:
			var u := k / 12.0 * left
			var end := k / 12.0
			var vane := smoothstep(0.12, 0.42, u) * (0.70 + 0.30 * u)
			# Round at the far end, however much of it is left.
			var half := long_ * (0.012 + 0.150 * vane) * sqrt(maxf(1.0 - pow(end, 6.0), 0.0)) + 0.6
			var p := at - way * long_ * u + side * long_ * 0.10 * u * u
			if wash == 0:
				half += EDGE
				p += way * EDGE * (1.6 if k == 0 else (-1.0 if k == 12 else 0.0))
			var color: Color = [LINE, PAPER.lerp(GOLD, smoothstep(0.35, 0.8, end)).lerp(ORANGE, smoothstep(0.7, 1.0, end)), GOLD.lerp(ORANGE, smoothstep(0.1, 0.8, end))][wash]
			# The shaded half of the vane.
			var inner := half if wash < 2 else -half * 0.25
			points.append_array([p + side * inner, p - side * half])
			colors.append_array([color, color])
			if k > 0:
				var b := k * 2
				triangles.append_array([b - 2, b - 1, b, b - 1, b + 1, b])
		solid(points, colors, triangles)
	line(PackedVector2Array([at, at - way * long_ * 0.5 * left + side * long_ * 0.025, at - way * long_ * 0.9 * left + side * long_ * 0.08 * left]), LINE, 1.6)


# Where the far end of such a feather burns.
static func feather_end(at: Vector2, way: Vector2, long_: float, burnt := 0.0) -> Vector2:
	var u := 0.92 * (1.0 - burnt)
	return at - way * long_ * u + way.orthogonal() * long_ * 0.10 * u * u


# A little sun: its corona turns one way, and streams behind it the more it rushes along `ahead`.
func sun(at: Vector2, radius: float, turn: float, ahead := Vector2.LEFT, rush := 0.0):
	if radius < 3.0:
		return
	const RAYS := 11
	for i in RAYS:
		var out := Vector2.from_angle(TAU * i / RAYS + turn * 0.6)
		var beat := 0.78 + 0.22 * sin(turn * 5.0 + i * 2.4)
		var astern := maxf(-out.dot(ahead), 0.0)
		var way := out.rotated(0.85).lerp(-ahead, rush * 0.9).normalized()
		var long_ := radius * beat * lerpf(0.86, 0.55 + 2.5 * astern, rush)
		var hook := lerpf(0.9, 0.45 * signf(out.cross(ahead)), rush)
		tongue(at + out * radius * 0.74, way, long_, radius * lerpf(0.23, 0.26, rush), hook, turn * 6.0 + i)
	ember(at, radius)
	burn()
	# Fire wheeling on its face.
	for i in 3:
		var points := PackedVector2Array()
		var colors := PackedColorArray()
		var triangles := PackedInt32Array()
		for k in 11:
			var u := k / 10.0
			var out := Vector2.from_angle(-turn * 1.7 + TAU * i / 3.0 + u * 1.75)
			var middle := radius * lerpf(0.90, 0.46, u)
			var half := radius * 0.085 * sin(PI * pow(u, 0.6))
			points.append_array([at + out * (middle + half), at + out * (middle - half)])
			colors.append_array([ORANGE, ORANGE.lerp(GOLD, 0.25)])
			if k > 0:
				var b := k * 2
				triangles.append_array([b - 2, b - 1, b, b - 1, b + 1, b])
		solid(points, colors, triangles)
