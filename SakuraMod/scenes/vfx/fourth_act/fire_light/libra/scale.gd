extends Node2D
# Libra's winged crest and the beam her pans hang from. It belongs to the encounter, not to a pan
# (docs/adr/0039); LibraVisualController hangs the dial, the points and the lines on it.
# It also keeps the time of her verdict: the scale wavers, then one pan comes down with all her weight.
# Origin: the red stone. 100 px to a unit.

const Gold := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/gold.gd")
const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const CREST := 0.72
# What the picture covers, in pixels, and its middle above the stone.
const SPAN := Vector2(1380, 500)
const RAISED := 45.0
const FINENESS := 1.5
# The beam rocks on its bearing like a stiff, heavy spring.
const STIFF := 60.0
const DAMP := 5.5
# Where the lines are tied, off the stone (LibraBeamVisual).
const TIPS := [Vector2(-621, -89), Vector2(595, -89)]

# The verdict, in seconds: the heavy pan is lifted, hangs, comes down; the players fall; all is over.
const LIFTED := 0.42
const LET_GO := 0.54
const DOWN := 0.68
const SENTENCE := 1.42
const RELEASE := 3.6
const OVER := 4.2
# How far the beam then leans beyond what the points give it, in degrees, and how far the crest is dragged down.
const LEAN := 5.0
const SUNK := 54.0
const PULL := 130.0
# How long a snapped line whips.
const WHIP := 0.42
const VANISH := 0.95

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/Scale.glb").instantiate()
var view := SubViewport.new()
var body := Sprite2D.new()
var crest: MeshInstance3D
var beam: MeshInstance3D
var crest_gold := Gold.new()
var beam_gold := Gold.new()
# How far the beam has been thrown off the balance, clockwise, in radians, and how fast it goes.
var thrown := 0.0
var speed := 0.0
var clock := 0.0
# The verdict: which way it goes (1 = the right pan is the heavy one), how fast it is told, on whom.
var age := INF
var way := 1.0
var haste := 1.0
var condemned := PackedVector2Array()
var doom := Steel.new()
var shine := Steel.new()
var snapped_ := [INF, INF]
var lengths := [0.0, 0.0]
var vanishing := INF


func _ready():
	crest = model.get_node("Crest")
	beam = model.get_node("Beam")
	crest.scale = Vector3.ONE * CREST
	crest.position.z = 0.6
	crest_gold.dress(crest, Vector3.ZERO)
	beam_gold.dress(beam, Vector3.ZERO)
	view.size = Vector2i(SPAN * FINENESS)
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(view)
	view.add_child(model)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = SPAN.y / 100.0
	camera.position = Vector3(0, RAISED / 100.0, 20)
	view.add_child(camera)
	camera.current = true
	doom.show_behind_parent = true
	add_child(doom)
	body.texture = view.get_texture()
	body.scale = Vector2.ONE / FINENESS
	body.position.y = -RAISED
	body.show_behind_parent = true
	add_child(body)
	add_child(shine)
	_process(0.0)


# A pan's weight goes to or from its side: `push` radians a second, clockwise.
func jolt(push: float):
	speed += push


# Tells when the pan strikes the deck and when the players fall, in seconds from now.
func judge(heavy_left: bool, feet: PackedVector2Array, how_fast: float) -> Vector2:
	way = -1.0 if heavy_left else 1.0
	haste = how_fast
	condemned = feet
	age = 0.0
	return Vector2(DOWN, SENTENCE) / haste


# A pan is gone: what is left of its line whips up round the beam.
func snap(left: bool, long_: float):
	snapped_[0 if left else 1] = 0.0
	lengths[0 if left else 1] = long_


# Nothing hangs from it any more.
func vanish():
	vanishing = minf(vanishing, 0.0) if is_finite(vanishing) else 0.0


func judging() -> bool:
	return age < OVER


# How much of the verdict stands after the pan is down: 1, and then let go again.
func stands() -> float:
	return 1.0 - smoothstep(RELEASE, OVER, age)


# From 0 (the heavy pan drawn up) to 1 (down).
func falls() -> float:
	return pow(clampf(inverse_lerp(LET_GO, DOWN, age), 0.0, 1.0), 2.2)


func shudder() -> float:
	var since := age - DOWN
	return exp(-since * 5.0) * cos(since * 26.0) if since > 0.0 else 0.0


# What the verdict does to the pans: the heavy one in pixels and in its share of the way to the deck, the
# light one in pixels.
func weights() -> Vector3:
	if not judging():
		return Vector3.ZERO
	var up := smoothstep(0.0, LIFTED, age)
	var down := falls()
	return Vector3(-PULL * up * (1.0 - down), down * stands(), (52.0 * up * (1.0 - down) + (-26.0 - 22.0 * shudder()) * down) * stands())


# How far the crest hangs lower than it should.
func sunk() -> float:
	return (SUNK * falls() + 9.0 * shudder()) * stands() if judging() else 0.0


func dusk() -> float:
	return smoothstep(0.0, 0.3, age) * stands() if judging() else 0.0


# What the verdict adds to the way the points tilt the beam.
func lean() -> float:
	if not judging():
		return thrown
	var up := smoothstep(0.0, LIFTED, age) * (1.0 - falls())
	var tremble := 0.35 * sin(age * 62.0) * up
	return thrown + way * deg_to_rad(-7.0 * up + tremble + (LEAN * falls() + 1.3 * shudder()) * stands())


func _process(delta: float):
	clock += delta
	age += delta * haste
	vanishing += delta
	snapped_[0] += delta
	snapped_[1] += delta
	var left := minf(delta, 0.1)
	while left > 0.0:
		var step := minf(left, 1.0 / 120.0)
		speed -= (thrown * STIFF + speed * DAMP) * step
		thrown += speed * step
		left -= step
	beam.rotation = Vector3(0, deg_to_rad(1.6) * sin(clock * 0.9), -lean())
	# The crest hangs from above and only follows a little, a moment later.
	crest.rotation = Vector3(deg_to_rad(2.5) * sin(clock * 0.8 + 1.0), deg_to_rad(6.0) * sin(clock * 0.62), -lean() * 0.18)
	var burning := burn()
	crest_gold.put("burn", burning)
	if is_finite(vanishing):
		crest_gold.put("gone", smoothstep(0.15, VANISH, vanishing))
		beam_gold.put("gone", smoothstep(0.0, VANISH - 0.15, vanishing))
		visible = vanishing < VANISH
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
	doom.wipe()
	shine.wipe()
	if judging():
		draw_doom()
		draw_stone(burning)
	for side in 2:
		if snapped_[side] < WHIP:
			draw_whip(side)
	doom.done()
	shine.done()


func burn() -> float:
	if not judging():
		return 0.0
	return clampf(0.75 * smoothstep(0.1, LET_GO, age) + 0.25 * smoothstep(LET_GO, DOWN, age), 0.0, 1.0) * stands()


# The stone looks at each of them: a flat shaft of its light that opens as the pan comes down.
func draw_doom():
	var open := (1.0 - pow(1.0 - clampf((age - DOWN + 0.03) / 0.13, 0.0, 1.0), 3.0)) * (1.0 - smoothstep(SENTENCE + 0.35, RELEASE, age))
	if open <= 0.0:
		return
	const SHADES := [[205.0, Color(0.46, 0.03, 0.12, 0.72)], [142.0, Color(0.78, 0.09, 0.12, 0.72)], [74.0, Color(1.0, 0.40, 0.20, 0.72)]]
	for foot in condemned:
		var at := to_local(foot)
		for shade in SHADES:
			var wide: float = shade[0] * open
			var color: Color = shade[1]
			# The pool it makes on the deck.
			var rim := PackedVector2Array()
			var colors := PackedColorArray()
			for k in 25:
				rim.append(at + Vector2(cos(PI * k / 24.0) * wide, sin(PI * k / 24.0) * wide * 0.22))
				colors.append(color)
			rim.append(Vector2(-wide * 0.16, 0))
			rim.append(Vector2(wide * 0.16, 0))
			colors.append(color)
			colors.append(color)
			doom.solid(rim, colors, Geometry2D.triangulate_polygon(rim))


# Hard rays, long and short in turn. They gather, then burst when the pan strikes.
func draw_stone(burning: float):
	var since := age - DOWN
	var burst := exp(-since * 3.2) if since > 0.0 else 0.0
	var long_ := 34.0 * burning + (84.0 + 330.0 * burst) * smoothstep(-0.02, 0.05, since) * stands()
	const RAYS := 16
	for shade in [2, 1, 0]:
		for i in RAYS:
			var out := Vector2.from_angle(TAU * i / RAYS + 0.04 * sin(clock * 5.0 + i))
			var far: float = (20.0 + long_ * ([1.0, 0.42, 0.7, 0.42][i % 4]) * (0.93 + 0.07 * sin(clock * 23.0 + i * 2.1))) * [0.7, 0.86, 1.0][shade]
			var half: float = out.orthogonal().length() * ([2.6, 5.4, 8.0][shade]) * burning
			var foot := out * 19.0
			var color: Color = Steel.tone(shade, 1.0)
			if far > 24.0 and half > 0.4:
				shine.face([foot + out.orthogonal() * half, out * far, foot - out.orthogonal() * half], [color, color, color])


func draw_whip(side: int):
	var k: float = snapped_[side] / WHIP
	var from: Vector2 = TIPS[side].rotated(lean())
	var long_: float = lengths[side] * (1.0 - k) * lerpf(0.8, 1.0, k)
	var points := PackedVector2Array()
	for i in 15:
		var u := i / 14.0
		var off := sin(u * 8.0 - k * 19.0) * 46.0 * u * sin(PI * minf(k * 1.6 + 0.15, 1.0))
		points.append(from + Vector2(off, long_ * u * (1.0 - 1.5 * k * u)))
	shine.line(points, Color("533724"), 6.0, 1.0 - k * k)
	shine.line(points, Color("e8b94f"), 3.0, 1.0 - k * k)
