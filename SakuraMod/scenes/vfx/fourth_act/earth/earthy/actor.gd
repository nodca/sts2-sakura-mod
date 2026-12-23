extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/earthy/earthy.png")
const CURVES := preload("curves.json")
const CHARGE_LINK := 24
const Geode := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd")
const Fissure := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/fissure.gd")
const RockShatter := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/rock_shatter.gd")
# Where the floor work sets out from under her train.
const HEM := Vector2(-70, 226)
# Her own meshes run on to where the stones and the wave would strike beside her; the room's
# stone takes over from them at these frames.
const HANDED_OVER := {"Rockfall": 0, "Landslide": 18}
# Frames the rift and the wave stay after the hit.
const LINGER := 8.0

var model: Node3D = preload("Earthy.glb").instantiate()
var effects: Node3D = preload("Orogeny.glb").instantiate()
var terra := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var enamel := ShaderMaterial.new()
var keys: Array
var layer: MeshInstance3D
var shape := -1
# The middle of everyone the move is for, and the floor under them.
var party: PackedVector2Array = [Vector2(-900, 0)]
var ground: PackedVector2Array = [Vector2(-900, 234)]
# The next Tremor's strength (Fissure.tier).
var tier := 0
var split_tier := 0
var clock := 0.0
# How far the rift or the wave has run, and how far it is spent. An attack sets the first; they
# go by the clock, whatever clip follows.
var reach := 0.0
var spent := 0.0
var wave := false
# Where the running rift goes, and the ones before it that are still closing: Tremor strikes
# the players one after another. Each is its end, tier and how far it is spent.
var split_at := Vector2.ZERO
var closing: Array[Array] = []
var floor_work := Geode.new()
var stones := Geode.new()


func _ready():
	contacts["Tremor"] = [12]
	contacts["Rockfall"] = [12, 18]
	contacts["RockfallCharge"] = [10]
	contacts["Landslide"] = [23]
	terra.shader = preload("terra.gdshader")
	terra.set_shader_parameter("portrait", PORTRAIT)
	terra.set_shader_parameter("pigments", preload("pigments.png"))
	ink.shader = preload("ink.gdshader")
	for mat in [terra, ink]:
		mat.set_shader_parameter("faults", preload("fault.png"))
	terra.next_pass = ink
	model.get_node("Earthy/Skeleton3D/Terra").material_override = terra
	enamel.shader = preload("orogeny.gdshader")
	for mesh: MeshInstance3D in effects.get_children():
		mesh.hide()
		mesh.material_override = enamel
	model.add_child(effects)
	# Leave the native hitbox in place and keep the train above the health bar.
	mount(model, Vector2i(1088, 1360), 12.0, 52.0)
	body.position.y = -25.0
	# What crosses the room passes before whoever stands there.
	for work in [floor_work, stones]:
		work.z_index = 1
		add_child(work)


func _process(delta: float):
	# The second hit's damage wait leads into the exact first pose of Charge.
	# Don't play the solo recovery if a reactive effect delays that transition.
	if clip == "Rockfall" and next_hit == 2:
		var step := delta * FPS * (2.0 if fast_cast else 1.0)
		if cursor < CHARGE_LINK:
			pose(minf(cursor + step, CHARGE_LINK))
	else:
		super._process(delta)
	clock += delta
	if clip in ["Tremor", "Landslide"] and cursor < contacts[clip][0] + LINGER:
		reach = maxf(reach, smoothstep(7.5, 11.0, cursor) if clip == "Tremor" else smoothstep(12.0, 22.0, cursor))
	elif reach > 0.0:
		spent = move_toward(spent, 1.0, delta / 0.55)
		if spent >= 1.0:
			reach = 0.0
	for old in closing:
		old[2] += delta / 0.55
	closing = closing.filter(func(old: Array) -> bool: return old[2] < 1.0)
	paint()


func face(points: PackedVector2Array, feet: PackedVector2Array):
	party.clear()
	ground.clear()
	for i in points.size():
		party.append(to_local(points[i]))
		ground.append(to_local(feet[i]))


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if action in ["Tremor", "Landslide"]:
		if reach >= 1.0 and not wave:
			closing.append([split_at, split_tier, spent])
		split_at = ground[0] if not ground.is_empty() else Vector2(-900, 234)
		split_tier = tier
		reach = 0.0
		spent = 0.0
		wave = action == "Landslide"
	return true


# The next Tremor's strength, told by the monster before it casts.
func deepen(strength: int):
	tier = clampi(strength, 0, Fissure.COUNT.size() - 1)


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The impact scene takes over from here within the same frame.
	paint()
	return true


func style_impact(effect: Node2D):
	if effect is Fissure:
		effect.tier = tier
	elif effect is RockShatter:
		effect.hit = next_hit


func paint():
	floor_work.wipe()
	stones.wipe()
	for old in closing:
		crack(old[0], old[1], 1.0, old[2])
	if reach > 0.0 and not ground.is_empty():
		if wave:
			roll()
		else:
			crack(split_at, split_tier, reach, spent)
	if clip == "Rockfall" and limit >= 0:
		throw()
	floor_work.done()
	stones.done()


# From under her palm the floor splits all the way to the target, and stone starts up along it.
func crack(to: Vector2, strength: int, run: float, gone: float):
	var path := Geode.crooked(HEM, to + Vector2(0, 2), 5, 17.0, 46.0)
	floor_work.rift(path, run, Fissure.WIDTH[strength], 1.0 - gone, 5, 1.0 + 0.25 * strength)
	for i in range(1, path.size() - 2):
		var out := clampf((run * (path.size() - 1) - i) / 1.6, 0.0, 1.0) * (1.0 - smoothstep(0.0, 0.7, gone))
		var tall := (24.0 + 34.0 * Geode.chance(i, 6.0)) * (1.0 + 0.3 * strength)
		floor_work.crystal(path[i] + Vector2(0, 5), (Geode.chance(i, 7.0) - 0.62) * 0.9, tall * out, 9.0 + 2.0 * strength, i + 90, 1.0 - gone)


# Stone heaves up out of the floor one crest after another, higher as it goes.
const CRESTS := 13


func roll():
	var far := ground[0]
	for feet in ground:
		if feet.x < far.x:
			far = feet
	var from := HEM + Vector2(-70, 4)
	var to := far + Vector2(190, 4)
	var run := reach * 1.18
	floor_work.rift(Geode.crooked(HEM, far, 9, 12.0, 52.0), minf(run, 1.0), 13.0, 1.0 - spent, 9, 1.2)
	for k in CRESTS:
		var s := k / (CRESTS - 1.0)
		var since := run - s
		if since <= 0.0:
			break
		var up := Geode.risen(since, 0.0, 9.0, 0.14)
		up *= lerpf(1.0, 0.46, smoothstep(0.10, 0.45, since)) * (1.0 - smoothstep(0.35 * s, 0.35 * s + 0.6, spent))
		var tall := lerpf(105.0, 285.0, s) * (0.62 + 0.62 * Geode.chance(k, 1.4)) * up
		var foot := from.lerp(to, s) + Vector2(20.0 * (Geode.chance(k, 2.4) - 0.5), 0)
		var girth := lerpf(20.0, 33.0, s) * (0.75 + 0.6 * Geode.chance(k, 3.4))
		floor_work.crystal(foot + Vector2(14, -12), -0.30 + 0.34 * (Geode.chance(k, 4.4) - 0.5), tall, girth, k * 3 + 100, 1.0 - spent)
		floor_work.crystal(foot + Vector2(-24, 2), -0.52 + 0.3 * (Geode.chance(k, 5.4) - 0.5), tall * (0.45 + 0.4 * Geode.chance(k, 6.4)), girth * 0.86, k * 3 + 101, 1.0 - spent)
		floor_work.crystal(foot + Vector2(26, 9), -0.06, tall * 0.44, girth * 0.80, k * 3 + 102, 1.0 - spent)
		if since < 0.30:
			floor_work.rubble(foot + Vector2(0, -20), since * 1.5, 5, 420.0, 13.0, 0.45, k * 7, Vector2(30, 10), 1)


# Each hand lifts a stone, holds it up and lets it fly over the heads of its targets.
# When it forms, when it leaves and when it is there, and where it hangs: right hand, left hand.
const LIFTS := [[2.5, 7.5, 11.0, Vector2(-136, -246)], [9.0, 14.0, 17.0, Vector2(-108, -238)]]


func throw():
	for i in range(LIFTS.size() - 1, next_hit - 1, -1):
		var it: Array = LIFTS[i]
		var grown := smoothstep(it[0], it[0] + 3.0, cursor)
		if grown <= 0.0:
			continue
		var hang: Vector2 = it[3] + Vector2(0, 74.0 * (1.0 - smoothstep(it[0], it[1], cursor)))
		var flown := clampf(inverse_lerp(it[1], it[2], cursor), 0.0, 1.0)
		var spin := Vector3(1.0 + i, clock * 2.0, clock * 1.3 - flown * 5.0)
		if flown <= 0.0:
			stones.gem(hang, 38.0 * grown, spin, 31 + i)
			for k in 6:
				var a := clock * 4.0 + k * TAU / 6.0
				stones.flake(hang + Vector2(cos(a) * 62.0, sin(a) * 20.0 + 6.0) * grown, 9.0 * grown, a + 1.4, sin(a))
			continue
		for body_at in party:
			var over := body_at + RockShatter.over(i)
			var top := hang.lerp(over, 0.5) + Vector2(0, -190)
			var at := hang.lerp(top, flown).lerp(top.lerp(over, flown), flown)
			var tail := PackedVector2Array()
			for k in 8:
				var u := maxf(flown - 0.07 * k, 0.0)
				tail.append(hang.lerp(top, u).lerp(top.lerp(over, u), u))
			for k in [-1.0, 0.0, 1.0]:
				var strand := tail.duplicate()
				for j in strand.size():
					strand[j] += Vector2(0, k * 26.0)
				stones.ribbon(strand, 9.0 if k == 0.0 else 5.0, Geode.GOLD)
			stones.gem(at, lerpf(38.0, RockShatter.SIZE, flown), spin, 31 + i)


func finish():
	# Instant can resolve both hits without a single process tick.
	if clip == "Rockfall" and next_hit == 2:
		pose(CHARGE_LINK)
		next_hit = 0
	super.finish()


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		keys = CURVES.data.clips[clip].keys
		if layer:
			layer.hide()
			if shape >= 0:
				layer.set_blend_shape_value(shape, 0.0)
		layer = effects.get_node_or_null("FX_" + clip)
		shape = -1

	var last := keys.size() - 1
	var i := mini(floori(frame), last)
	var j := mini(i + 1, last)
	for channel in CURVES.data.channels.size():
		var value := lerpf(keys[i][channel], keys[j][channel], frame - i)
		var param: String = CURVES.data.channels[channel]
		terra.set_shader_parameter(param, value)
		if param == "dissolve":
			ink.set_shader_parameter(param, value)

	# Each active exposure is one absolute shape. The rest mesh is never drawn.
	if layer:
		var key := layer.find_blend_shape_by_name("F%02d" % roundi(frame))
		if key == shape:
			return
		if shape >= 0:
			layer.set_blend_shape_value(shape, 0.0)
		shape = key
		layer.visible = shape >= 0 and frame < HANDED_OVER.get(clip, 1000)
		if shape >= 0:
			layer.set_blend_shape_value(shape, 1.0)


func cast_contact() -> float:
	return windup_seconds() - 1.0 / FPS if clip in ["Tremor", "Rockfall", "Landslide"] else -1.0


func owns_impact() -> bool:
	return clip == "RockfallCharge"
