extends "res://SakuraMod/scenes/vfx/fourth_act/common/cel_actor.gd"

const Sol := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/sol.gd")
const Shafts := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/shafts.gd")
const Corona := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/corona.gd")
const Illumination := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/illumination.gd")
const Nimbus := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/nimbus.gd")
const Grace := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/grace.gd")
const SCALE := 51.0
const STRUCK := 32
# The light of these moves is drawn below; the strokes for them in Helios.glb stay unseen.
const HANDED_OVER := {"Radiance": 0, "Benediction": 0, "BenedictionHeal": 0, "Judgment": 0}
# When the sun in her hand calls the one in the sky, when that one answers, and when the first
# and the last shaft leave it, in frames.
const CALL := 18.0
const ANSWER := 21.5
const FIRST := 22.0
const LAST := 26.0
const FALL := 2.2
const LINGER := 9.0
# How dark the day goes for each move, and until which frame. Only Judgment brings the dusk.
const DIM := {"Radiance": [0.42, 20.0], "Benediction": [0.45, 34.0], "BenedictionHeal": [0.45, 34.0],
		"Judgment": [1.0, STRUCK + LINGER]}
# When what each move sends sets out, and when it is there: the flash, the cloud, the light on
# herself, the shafts.
const SENT := {"Radiance": [14.4, 16.0], "Benediction": [5.0, 15.0], "BenedictionHeal": [14.0, 18.0],
		"Judgment": [FIRST, LAST + FALL]}
# The floor under her own feet, and how long the sky's sun flares when she is empowered.
const FEET := Vector2(0, 234)
const SURGE := 1.7
# Where the sky's sun stands when there is no painting behind her.
const NO_SKY := Vector2(-370, -490)

# The floor under whoever the move is for, and the middle of each of them.
var ground := Vector2(-900, 234)
var floors := PackedVector2Array([Vector2(-900, 234)])
var bodies := PackedVector2Array([Vector2(-900, 0)])
var cards := 5
var clock := 0.0
# How far what she sends has come, how dark the day has gone and how far its sun has opened.
var reach := 0.0
var gloom := 0.0
var answer := 0.0
var sky := Corona.new()
var halo := Corona.new()
var glory := Sol.new()
var shafts := Shafts.new()
var panes := Sol.new()
var painting: TextureRect
# How far she is empowered (the standee's own glow), and the age of the flare that hails it.
var zeal := 0.0
var surge := SURGE
var crown := Corona.new()
var clouds: Array[Nimbus] = []


func _ready():
	contacts["Radiance"] = [17]
	contacts["Benediction"] = [22]
	contacts["BenedictionHeal"] = [19]
	contacts["Judgment"] = [STRUCK]
	crown.lay(0.55)
	surface.shader = preload("aurora.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/light/light.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	mount_cel(preload("Light.glb").instantiate(), preload("Helios.glb").instantiate(),
			preload("curves.json"), preload("ink.gdshader"),
			preload("helios.gdshader"), "Light/Skeleton3D/Aurora", SCALE)
	for behind in [glory, halo, crown, sky]:
		behind.show_behind_parent = true
		add_child(behind)
		move_child(behind, 0)
	# What falls on the target passes before whoever stands there.
	for over in [shafts, panes]:
		over.z_index = 1
		add_child(over)


func _exit_tree():
	darken(0.0)


func _process(delta: float):
	super._process(delta)
	clock += delta
	var pace := delta * (2.0 if fast_cast and limit >= 0 else 1.0)
	var judging := clip == "Judgment" and cursor < STRUCK + LINGER
	kindle(delta)
	var dim: Array = DIM.get(clip, [0.0, 0.0])
	var dusk: float = dim[0] if cursor < dim[1] and (cursor > 7.0 or not judging) else 0.0
	if surge < SURGE * 0.5:
		dusk = maxf(dusk, 0.55)
	gloom = move_toward(gloom, dusk, pace / (0.5 if dusk > gloom else 0.9))
	answer = move_toward(answer, 1.0 if judging and cursor > ANSWER else 0.0, pace / (0.16 if judging else 0.45))
	reach = sent() if limit >= 0 else 0.0
	darken(smoothstep(0.0, 1.0, gloom))
	paint()


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	# The room may hang its painting after she has entered it.
	find_painting()
	return true


func sent() -> float:
	return clampf(inverse_lerp(SENT[clip][0], SENT[clip][1], cursor), 0.0, 1.0) if clip in SENT else 0.0


func find_painting():
	if not is_instance_valid(painting) and is_inside_tree():
		painting = get_tree().get_first_node_in_group("eternal_day") as TextureRect


func face(points: PackedVector2Array, feet: PackedVector2Array):
	if feet.is_empty() or points.is_empty():
		return
	ground = to_local(feet[0])
	floors.clear()
	bodies.clear()
	for each in feet:
		floors.append(to_local(each))
	for each in points:
		bodies.append(to_local(each))


# The standee's state glow is how the monster says she is below the line that empowers her.
func kindle(delta: float):
	var glow: Variant = body.material.get_shader_parameter("state_glow") if body.material is ShaderMaterial else null
	var now := clampf(glow / 0.7, 0.0, 1.0) if glow is float else 0.0
	if now > zeal and zeal == 0.0:
		surge = 0.0
		find_painting()
	zeal = now
	surge = minf(surge + delta, SURGE)


# How many cards the next Judgment finds in the hand, told by the monster before it casts.
func judge(hand: int):
	cards = clampi(hand, 1, Sol.MOST)


func darken(depth: float):
	if is_instance_valid(painting):
		painting.material.set_shader_parameter("gloom", depth)


# The middle of the sun in the painting, in global coordinates.
func high_sun() -> Vector2:
	if not is_instance_valid(painting):
		return to_global(NO_SKY)
	var centre: Vector2 = painting.get_node("Sun").material.get_shader_parameter("sun_center")
	return painting.get_global_transform() * (painting.size * centre)


# The middle of the sun over her hand.
func hand_sun() -> Vector2:
	return joint("Sun")


func joint(bone: String) -> Vector2:
	var skeleton: Skeleton3D = view.get_child(0).get_node("Light/Skeleton3D")
	var at := skeleton.global_transform * skeleton.get_bone_global_pose(skeleton.find_bone(bone)).origin
	return Vector2(at.x, -at.y) * SCALE


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The impact scene takes over from here within the same frame.
	reach = 0.0
	paint()
	return true


func style_impact(effect: Node2D):
	if effect is Illumination:
		effect.cards = cards
		effect.source = high_sun()
	elif effect is Grace:
		effect.source = high_sun()
		effect.drift = clock


func pose(frame: float):
	super.pose(frame)
	if layer and frame >= HANDED_OVER.get(clip, INF):
		layer.hide()


func paint():
	for each in [glory, shafts, panes]:
		each.wipe()
	for each in [sky, halo, crown] + clouds:
		each.hide()
	match clip:
		"Radiance": radiance()
		"Benediction": benediction()
		"BenedictionHeal": healing()
	if clip == "Judgment" or answer > 0.0:
		judgment()
	empowered()
	for each in [glory, shafts, panes]:
		each.done()


# Behind her crown for as long as she is empowered; the sky's sun flares when it begins.
func empowered():
	if zeal > 0.0:
		var breath := 1.0 + 0.05 * sin(clock * 1.7)
		crown.blaze(joint("Head") + Vector2(6, -34), 78.0, 1.1 * zeal * breath, clock, 1.5 * zeal, 1.0, 1.0 - gloom)
	if surge < SURGE and answer <= 0.0:
		var k := surge / SURGE
		var open := 1.15 * (1.0 - pow(1.0 - minf(k / 0.22, 1.0), 3.0)) * (1.0 - 0.6 * k)
		sky.blaze(to_local(high_sun()), Sol.DISC + 5.0, open, clock, 1.0 - smoothstep(0.35, 1.0, k))


# She draws the sun in to her shoulder, where it gathers, and flings its light in the eyes.
func radiance():
	var hand := hand_sun()
	var held := smoothstep(4.0, 12.0, cursor) * (1.0 - 0.45 * smoothstep(12.0, 14.5, cursor)) + 0.9 * smoothstep(14.5, 16.0, cursor)
	held *= 1.0 - smoothstep(18.0, 30.0, cursor)
	halo.blaze(hand, 17.0, 1.35 * held, clock * 2.0 + 40.0, minf(held, 1.0), 1.0, 1.0 - gloom)
	var run := sent()
	var gone := inverse_lerp(15.6, 17.4, cursor)
	if run <= 0.0 or gone >= 1.0:
		return
	for to in bodies:
		var across := (to - hand).orthogonal().normalized()
		for i in 34:
			# Crowded round the middle, with a few strays.
			var lane := pow(Sol.chance(i, 1.0), 1.6) * (1.0 if i % 2 else -1.0)
			var late := 0.34 * Sol.chance(i, 2.0)
			var tip := clampf((run - late) / 0.66, 0.0, 1.0)
			var tail := maxf(tip - lerpf(0.35, 0.95, Sol.chance(i, 7.0)), clampf(gone * 1.34 - late, 0.0, 1.0))
			if tip <= tail:
				continue
			var end := to + across * lane * 92.0
			var from := hand.lerp(end, tail)
			var head := hand.lerp(end, tip)
			var thick := across * (3.4 if i == 0 else lerpf(0.7, 1.7, Sol.chance(i, 5.0)))
			var tint := Sol.PALE.lerp(Sol.GOLD, 0.8 * absf(lane))
			var wide := from.lerp(head, 0.8)
			glory.face([from, wide + thick, head, wide - thick], [Color(Sol.GOLD, 0.0), tint, Sol.PALE, tint])


# A cloud leaves the one in her hand for the head of everyone she means, and begins to part.
func benediction():
	if limit < 0:
		return
	var hand := joint("Cloud")
	for i in floors.size():
		var over := floors[i] + Sol.OVER
		var go := smoothstep(0.0, 1.0, sent())
		var at := hand.lerp(over, go) - Vector2(0, 90.0 * sin(PI * go))
		var grown := smoothstep(4.0, 17.0, cursor)
		cloud(i).hang(at, lerpf(34.0, Sol.CLOUD, go), 0.35 + 0.65 * grown, Sol.AJAR * smoothstep(17.0, 21.0, cursor), clock,
				at.direction_to(to_local(high_sun())), smoothstep(4.0, 7.0, cursor))


# The same cloud over herself: its light washes her clean.
func healing():
	var over := FEET + Vector2(10, -620)
	var grown := smoothstep(0.0, 11.0, cursor) * (1.0 - 0.75 * smoothstep(33.0, 45.0, cursor))
	var out := smoothstep(30.0, 39.0, cursor)
	var part := smoothstep(10.0, 18.0, cursor) * (1.0 - out)
	# It comes over from whoever it stood above.
	var at := over + Vector2(-430, -50) * (1.0 - smoothstep(0.0, 13.0, cursor))
	cloud(0).hang(at, 235.0, 0.3 + 0.7 * grown, part, clock, over.direction_to(to_local(high_sun())),
			smoothstep(0.0, 6.0, cursor) * (1.0 - smoothstep(38.0, 45.0, cursor)))
	var fall := sent()
	if fall <= 0.0:
		return
	shafts.pool(FEET, 210.0, Sol.SLANT, 0.8 * smoothstep(17.0, 20.0, cursor) * (1.0 - out))
	shafts.through(over, FEET, fall, 0.6 * (1.0 - out), clock)
	panes.motes(FEET + Vector2(0, -130), (cursor - 18.0) / FPS, 30, Vector2(150, 120), 260.0, 18.0, 1.15, 21)


func cloud(i: int) -> Nimbus:
	while clouds.size() <= i:
		var fresh := Nimbus.new()
		fresh.z_index = 1
		add_child(fresh)
		clouds.append(fresh)
	return clouds[i]


func judgment():
	var high := to_local(high_sun())
	# With the day gone dark its sun shows a corona, which leaps out as hers calls it.
	var open := 1.0 + 2.2 * pow(answer - 1.0, 3.0) + 1.2 * pow(answer - 1.0, 2.0)
	sky.blaze(high, Sol.DISC + 5.0, open, clock, answer)
	if clip != "Judgment":
		return
	var hand := hand_sun()
	var held := smoothstep(13.0, 20.0, cursor) * (1.0 - smoothstep(STRUCK + 2.0, STRUCK + 14.0, cursor))
	halo.blaze(hand, 15.0, 1.15 * held, clock + 40.0, 0.9 * held)
	# A thread of light runs from her sun up to the other.
	var run := inverse_lerp(CALL, ANSWER, cursor)
	if run > 0.0 and run < 1.5:
		var a := hand.lerp(high, clampf(run * 1.5 - 0.7, 0.0, 1.0))
		var b := hand.lerp(high, clampf(run * 1.15, 0.0, 1.0))
		var side := (b - a).orthogonal().normalized() * 4.5
		glory.face([a, a.lerp(b, 0.7) + side, b, a.lerp(b, 0.7) - side], [Sol.GOLD, Sol.PALE, Sol.PALE, Sol.PALE])
		glory.gleam(b, 46.0, clock * 3.0)
	if limit < 0:
		return
	var shut := lerpf(1.0, Sol.HELD_OPEN, smoothstep(28.0, 31.0, cursor))
	for i in cards:
		var start := lerpf(FIRST, LAST, i / maxf(cards - 1.0, 1.0))
		var fallen := clampf((cursor - start) / FALL, 0.0, 1.0)
		if fallen <= 0.0:
			continue
		var foot := ground + Sol.foot(i, cards, shut) + Sol.BEHIND * (1.0 - shut)
		var from := Sol.rise(high, foot)
		shafts.shaft(from, foot, 7.0, Sol.SLIT, 0.8, fallen * fallen)
		if fallen >= 1.0:
			panes.pane(foot, Sol.SLIT, (foot.x - from.x) / (foot.y - from.y), Sol.up_to(cursor - start - FALL))
