extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 56.0
const HEIGHT := 12.0
const RES := Vector2i(1056, 1344)
const Gale := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/gale.gd")
const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
# Frames on which the drill and the whirlwind leave her, and a lash's flight before its hit.
const LAUNCH := 8
const CAST := 13
const LASH := 5.0
const FEET := Vector2(0, 234)
# The ATTENDANT slot as seen from BOSS (WindEncounters).
const ATTENDANT := Vector2(-360, 30)
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/wind/windy.png")
const PIGMENTS := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/pigments.png")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/Windy.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Windy/Skeleton3D")
var right := skeleton.find_bone("Digit.R3")
var left := skeleton.find_bone("Digit.L3")
var gale := Gale.new()
var target := Vector2(-600, 0)
var clock := 0.0
var breeze := ShaderMaterial.new()
var ink := ShaderMaterial.new()


func _ready():
	contacts["WindBlades"] = [9, 15, 21, 27, 33]
	contacts["Gust"] = [17]
	contacts["Summon"] = [11]
	contacts["HeavyGale"] = [25]
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/ink.gdshader")
	breeze.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/breeze.gdshader")
	breeze.set_shader_parameter("portrait", PORTRAIT)
	breeze.set_shader_parameter("pigments", PIGMENTS)
	breeze.next_pass = ink
	skeleton.get_node("Sylph").material_override = breeze
	# Her wind passes behind her, and before whoever stands in front of her.
	gale.remove_child(gale.back)
	gale.back.show_behind_parent = true
	gale.z_index = 1
	add_child(gale.back)
	mount(model, RES, HEIGHT, SCALE)
	add_child(gale)
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("soften_ink", true)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
	return true


func palm(hand: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(hand).origin
	return Vector2(p.x, -p.y) * SCALE


func pose(frame: float):
	super.pose(frame)
	var glow := 0.0
	var blink := 0.0
	match clip:
		"Idle":
			blink = smoothstep(50, 52, frame) * (1.0 - smoothstep(53, 56, frame))
		"Hit":
			blink = smoothstep(1, 3, frame) * (1.0 - smoothstep(6, 10, frame))
		"Death":
			blink = smoothstep(4, 9, frame)
			var fade := smoothstep(14, 43, frame)
			ink.set_shader_parameter("release", fade)
			breeze.set_shader_parameter("release", fade)
		_:
			var last: int = contacts[clip][-1]
			glow = smoothstep(0, 8, frame) * (1.0 - smoothstep(last, last + 9, frame))
			if clip == "Summon":
				blink = smoothstep(2, 5, frame) * (1.0 - smoothstep(13, 18, frame))
	breeze.set_shader_parameter("light_up", glow)
	breeze.set_shader_parameter("blink", blink)


# Seconds the cast waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, limit / FPS - 0.05) if clip in ["WindBlades", "Gust", "HeavyGale"] else -1.0


func _process(delta: float):
	super(delta)
	clock += delta
	gale.wipe(clock)
	match clip:
		"WindBlades":
			lash()
		"Gust":
			bore()
		"HeavyGale":
			raise_whirlwind()
		"Summon":
			weave_attendant()
		"Death":
			unravel()
	gale.done()


# Air drawn into a point in scrolls, tightest just before it goes.
func draw_in(at: Vector2, t: float, reach: float, half_width: float):
	if t <= 0.0 or t >= 1.0:
		return
	for i in 4:
		var path := PackedVector2Array()
		for k in 33:
			var s := k / 32.0
			var angle := i * TAU / 4.0 + s * 4.6 + t * 1.6
			path.append(at + Vector2.from_angle(angle) * reach * pow(1.0 - s, 1.3) * (1.0 - 0.3 * t))
		gale.front.stroke(path, t * 1.5 - 0.5, t * 1.5, half_width, 1.0, 0.45, 0.6, 0.0, -1.0)


# Every beat of WindBlades sends a ribbon from the open hand that arrives with its hit.
func lash():
	var hits: Array = contacts["WindBlades"]
	draw_in(palm(right), cursor / 6.0, 150.0, 10.0)
	for n in hits.size():
		var t: float = (cursor - (hits[n] - LASH)) / LASH
		if t <= 0.0 or t >= 2.2:
			continue
		var from := palm(right)
		var side := 1.0 if n % 2 else -1.0
		var last: bool = n == hits.size() - 1
		var way := Brush.curve(from, from.lerp(target, 0.55) + Vector2(0, side * (170.0 if last else 130.0)), target + Vector2(20, side * 50))
		var head := smoothstep(0.0, 1.0, t)
		var tail := pow(clampf(t * 0.62 - 0.36, 0.0, 1.0), 1.1)
		gale.front.stroke(way, tail, head, 24.0 if last else 19.0, 1.0, 0.72, 0.6, 0.0, -side)
		var beside := PackedVector2Array()
		for k in way.size():
			beside.append(way[k] + Vector2(0, side * 34.0 * sin(k / 24.0 * PI)))
		gale.front.stroke(beside, tail + 0.05, head - 0.12, 6.0, 1.0, 0.7, 0.7, 0.0, -side)


# Gust: wound up on the palm, then bored straight through to the target.
func bore():
	draw_in(palm(right), cursor / (LAUNCH + 1.0), 190.0, 15.0)
	var t: float = (cursor - LAUNCH) / (contacts["Gust"][0] - LAUNCH)
	if t > 0.0 and t < 1.0:
		var head := pow(t, 1.25) * 1.04
		gale.drill(palm(right), target, maxf(head - 0.5, 0.0), head, clock * 26.0)


# HeavyGale: ribbons off both hands wind up a whirlwind before her, which walks to the target.
func raise_whirlwind():
	var hit: int = contacts["HeavyGale"][0]
	if cursor >= hit:
		return
	var grown := smoothstep(1.0, CAST, cursor)
	var from := FEET + Vector2(-175, 12)
	var walk := pow(clampf((cursor - CAST) / (hit - 1.0 - CAST), 0.0, 1.0), 1.5)
	var foot := from.lerp(Vector2(target.x, FEET.y + 20.0), walk)
	gale.whirl(foot, clock * 1.9, lerpf(0.12, 1.0, grown), 0.0, 70.0 * sin(walk * PI))
	var feed := cursor / (CAST + 3.0)
	for hand in [right, left]:
		var side := 1.0 if hand == left else -1.0
		var rim := foot + Vector2(side * 60.0, -470.0 * grown)
		var way := Brush.curve(palm(hand), palm(hand).lerp(rim, 0.5) + Vector2(side * 40.0, -110), rim)
		gale.front.stroke(way, feed * 1.7 - 0.72, feed * 1.6, 13.0, 1.0, 0.6, 0.5, 0.0, side)


# Summon: both hands spin a cocoon where the attendant will stand; it opens on them.
func weave_attendant():
	var hit: int = contacts["Summon"][0]
	var t := cursor / hit
	var open := clampf((cursor - hit) / 15.0, 0.0, 1.0)
	if open >= 1.0:
		return
	var wide := 1.0 + 1.1 * (1.0 - pow(1.0 - open, 2.0))
	for i in 6:
		gale.coil(ATTENDANT + Vector2(0, 190), i * 62.0, 95.0 + i * 62.0, i * 1.9 + clock * 9.0, 1.1,
			func(s): return (34.0 + 92.0 * sin(clampf((i + s) / 7.0, 0.0, 1.0) * PI)) * wide,
			pow(open, 1.3), clampf(t * 2.0 - 0.45 - i * 0.09, 0.0, 1.0), 17.0, 1.0, 0.4)
	for hand in [right, left]:
		var side := 1.0 if hand == left else -1.0
		var end := ATTENDANT + Vector2(0, 60.0 * side)
		var way := Brush.curve(palm(hand), palm(hand).lerp(end, 0.5) + Vector2(0, -150.0 if hand == left else 90.0), end)
		gale.front.stroke(way, t * 1.1 - 0.42, t * 1.7, 14.0, 1.0, 0.6, 0.6, 0.0, side)
	gale.scatter(ATTENDANT, (cursor - hit) / 17.0, PackedFloat32Array([PI + 0.45, -0.6]), 290.0, 15.0, 52.0)


# Death: her silk lets go from the feet up, climbs round where she was and rolls away.
func unravel():
	for i in 9:
		var t := (cursor - 10.0 - i * 2.4) / 21.0
		if t <= 0.0 or t >= 1.0:
			continue
		var low := -220.0 + i * 38.0
		gale.coil(Vector2.ZERO, low, low + 300.0 + 40.0 * t, i * 2.4 + t * 2.4, 1.2,
			func(s): return lerpf(62.0, 165.0, s) * (0.8 + 0.7 * t),
			t * 1.35 - 0.35, t * 1.5, 15.0 - i % 3 * 3.0, 1.0, 0.6)
	gale.scatter(Vector2(0, -190), (cursor - 30.0) / 22.0, PackedFloat32Array([-2.4, -1.75, -0.8]), 240.0, 13.0, 50.0)
