extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/umbra.gd")
const ClawHit := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/claw_hit.gd")
const MawHit := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/maw_hit.gd")

# The ten relative shape keys share the mesh's original skin weights.
const DRAPE := [18, 23, 26, 29, 32, 34, 36, 39, 42, 45, 49]
const SPAN := Vector2(16.5, 12.75)
const CENTER := Vector2(-1.1, 5.25)
const RESOLUTION := 64
const SCALE := 49.0
const ORIGIN := Vector2(-86, 234)

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/Shadow.glb").instantiate()
var cloak: MeshInstance3D = model.get_node("Skeleton3D/Cloak")
var skeleton: Skeleton3D = model.get_node("Skeleton3D")
var cowl := skeleton.find_bone("Cowl")
var waist := skeleton.find_bone("Waist")
# Where the target's body is.
var target := Vector2(-900, 0)
var clock := 0.0
# How far the dark has run out to the target and how much of it lies there. An attack sets
# both; they go home by themselves, whatever clip follows.
var reach := 0.0
var soak := 0.0
var behind := Umbra.new()
var over := Umbra.new()
var floor_dark := Umbra.new()
# Laid out from the floor under the target, like the impact scenes.
var grip := Umbra.new()
var silk := ShaderMaterial.new()


func _ready():
	contacts["ShadowClaws"] = [14, 24, 35]
	contacts["ShadowBite"] = [23]
	contacts["ShadowVeil"] = [25]
	contacts["ShadowSurge"] = [26]
	blend = 0.0
	player = model.get_node("AnimationPlayer")
	var standee := get_parent() as Sprite2D
	scale = Vector2.ONE / standee.scale
	view.size = Vector2i(SPAN * RESOLUTION)
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(view)
	view.add_child(model)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = SPAN.y
	camera.position = Vector3(CENTER.x, CENTER.y, 30)
	view.add_child(camera)
	camera.current = true
	silk.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/silk.gdshader")
	silk.set_shader_parameter("ink", preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/ink.png"))
	cloak.material_override = silk
	player.speed_scale = 0.0
	begin("Idle")

	# Keep the original hitbox, intent and feet. Only the rendered sprite changes.
	body.texture = view.get_texture()
	body.scale = Vector2.ONE * SCALE / RESOLUTION
	body.position = ORIGIN + Vector2(CENTER.x, -CENTER.y) * SCALE
	body.material = standee.material
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("viewport_texel_scale", standee.scale.y / body.scale.y)
	add_child(body)
	add_child(over)
	add_child(behind)
	move_child(behind, 0)
	# What crosses the room passes before whoever stands there.
	for layer in [grip, floor_dark]:
		layer.z_index = 1
		add_child(layer)
	standee.material = null
	standee.self_modulate.a = 0.0


func pose(frame: float):
	cursor = frame
	player.seek(frame / FPS, true)
	if clip == "Death":
		for i in cloak.get_blend_shape_count():
			var weight := clampf(inverse_lerp(DRAPE[i], DRAPE[i + 1], frame), 0.0, 1.0)
			if i + 2 < DRAPE.size():
				weight -= clampf(inverse_lerp(DRAPE[i + 1], DRAPE[i + 2], frame), 0.0, 1.0)
			cloak.set_blend_shape_value(i, weight)
		silk.set_shader_parameter("drain", smoothstep(11.0, 25.0, frame))
		silk.set_shader_parameter("pooled", clampf((frame - 24.0) / 12.0, 0.0, 1.0))
		body.self_modulate.a = 1.0 - smoothstep(68.0, 86.0, frame)
	view.render_target_update_mode = SubViewport.UPDATE_ONCE


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		var next := to_local(aim)
		if next.distance_to(target) > 40.0:
			# Another player: it sets out from the cloak again.
			reach = 0.0
			soak = 0.0
		target = next
	return true


# The bite opens and shuts too slowly for its wait.
func windup_delta(delta: float) -> float:
	return super.windup_delta(delta) * (BITE_RATE if limit >= 0 and clip == "ShadowBite" else 1.0)


# Seconds an attack waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	match clip:
		"ShadowClaws": return maxf(0.0, limit / FPS - 0.05)
		"ShadowBite": return maxf(0.0, limit / FPS / BITE_RATE - 0.05)
	return -1.0


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The impact scene takes over from here within the same frame.
	paint()
	return true


func style_impact(effect: Node2D):
	if effect is ClawHit:
		effect.hit = next_hit


func _process(delta: float):
	super._process(delta)
	clock += delta
	var hits: Array = contacts.get(clip, [])
	if clip in ["ShadowClaws", "ShadowBite"] and cursor < hits.back() + LINGER:
		var arrive: float = hits[0] - 4.0 if clip == "ShadowClaws" else hits[0] - 11.0
		reach = maxf(reach, smoothstep(1.0, arrive, cursor))
		soak = maxf(soak, smoothstep(arrive - 2.0, arrive + 3.0, cursor))
	else:
		soak = move_toward(soak, 0.0, delta / 0.22)
		if soak < 0.35:
			reach = move_toward(reach, 0.0, delta / 0.30)
	paint()


func paint():
	for layer in [behind, over, floor_dark, grip]:
		layer.wipe()
	grip.position = Vector2(target.x, FEET)
	stretch()
	match clip:
		"ShadowClaws": raise_claws()
		"ShadowBite": raise_maw()
		"ShadowVeil": swathe()
		"ShadowSurge": flare()
	for layer in [behind, over, floor_dark, grip]:
		layer.done()


# Its shadow runs along the floor to the target, fingers first, and spreads under it.
const HEM := Vector2(-190, 236)
const FEET := 234.0
const BITE_RATE := 1.5
const LINGER := 9.0


func stretch():
	if reach <= 0.01:
		return
	var goal := Vector2(target.x, FEET + 4.0)
	var head := HEM.lerp(goal, reach)
	var path := PackedVector2Array()
	var widths := PackedFloat32Array()
	for i in 41:
		var s := i / 40.0
		path.append(HEM.lerp(head, s) + Vector2(0, 7.0 * sin(s * 10.0 - clock * 5.0) * sin(PI * s)))
		widths.append(lerpf(20.0, 8.0, sin(PI * minf(s * 0.62, 0.5))) + 2.2 * sin(s * 23.0 + clock * 7.0))
	floor_dark.strip(path, widths, 2.0)
	# A hand laid flat on the floor.
	var hand := 1.0 - soak
	if hand > 0.02:
		for i in 5:
			var out := Vector2.from_angle(PI + (i - 2) * 0.34) * (150.0 - 18.0 * absf(i - 2)) * hand
			var tip := head + Umbra.flat(out) * Vector2(1.0, 1.35)
			var knuckle := head + Umbra.flat(out.rotated((i - 2) * 0.16) * 0.55) * Vector2(1.0, 1.7)
			floor_dark.strip(Umbra.bend(head + Vector2(12, 0), knuckle, tip, 12), Umbra.taper(12, 7.0, 7.5), 1.8)
	floor_dark.pool(goal if soak > 0.0 else head, lerpf(34.0, 172.0, soak), clock * 1.6, 5, 1.3)


# The next talons come out of it and wait for the hit.
func raise_claws():
	if limit < 0 or next_hit >= ClawHit.LAST + 1:
		return
	var hit: float = contacts[clip][next_hit]
	var out := smoothstep(hit - 5.0, hit - 1.0, cursor)
	for side: float in ClawHit.sides(next_hit):
		grip.claw(side, 0.0, out)


# The same maw it opens in its hood stands up round the target.
func raise_maw():
	if limit < 0:
		return
	var out := smoothstep(12.5, 19.5, cursor)
	for side in [-1.0, 1.0]:
		grip.jaw(side, MawHit.LENGTH, lerpf(0.16, MawHit.GAPE, smoothstep(15.0, 22.0, cursor)), out)


func spot(bone: int) -> Vector2:
	var at := skeleton.get_bone_global_pose(bone).origin
	return ORIGIN + Vector2(at.x, -at.y) * SCALE


# The middle of the cloak at `h` of its height, from the floor to the top of the hood.
func trunk(h: float) -> Vector2:
	var hips := spot(waist)
	var crown := spot(cowl) + Vector2(4, -34)
	return Vector2(hips.x + 14.0, FEET).lerp(hips, h).lerp(hips.lerp(crown, h), h)


# The dark climbs the cloak in three windings, is drawn tight on the contact and sinks into
# its folds from the hem up: that is what mends it.
const WINDINGS := 3
const TURNS := 1.3


func swathe():
	var tight := smoothstep(17.0, 25.0, cursor)
	var gleam := smoothstep(23.0, 26.0, cursor) * (1.0 - smoothstep(31.0, 40.0, cursor))
	for i in WINDINGS:
		var head := smoothstep(2.0 + 2.5 * i, 18.0 + 2.0 * i, cursor)
		var tail := smoothstep(24.0 + i, 37.0 + i, cursor)
		if head - tail < 0.10:
			continue
		var run := PackedVector2Array()
		var widths := PackedFloat32Array()
		var front := true
		for j in 61:
			var s := lerpf(tail, head, j / 60.0)
			var turn := i * TAU / WINDINGS + 0.6 + TAU * TURNS * s
			var radius := lerpf(122.0, 58.0, pow(s, 0.8)) * lerpf(1.10, 0.88, tight)
			var before := sin(turn) > 0.0
			if j > 0 and before != front:
				wind(run, widths, front, gleam)
				run = run.slice(-1)
				widths = widths.slice(-1)
			front = before
			run.append(trunk(s) + Vector2(cos(turn), sin(turn) * 0.30) * radius)
			# On the far side the front of it slips in under a fold.
			var tuck := pow(sin(turn), 0.5) if before and cos(turn) > 0.0 else 1.0
			widths.append(tuck * lerpf(19.0, 11.0, s) * pow(sin(PI * clampf(j / 60.0, 0.02, 0.98)), 0.55) * lerpf(1.0, 0.6, smoothstep(26.0, 38.0, cursor)))
		wind(run, widths, front, gleam)
	# Loose pieces are drawn in after it.
	for i in 12:
		var t := (cursor - 9.0 - 1.3 * i) / 12.0
		if t > 0.0 and t < 1.0:
			var way := Vector2.from_angle(i * 2.4)
			var home := trunk(0.2 + 0.05 * i)
			(over if i % 2 else behind).scrap(home + way * Vector2(230, 150) * (1.0 - t * t), 25.0 * sin(PI * t), way.angle() + 1.2)


func wind(run: PackedVector2Array, widths: PackedFloat32Array, front: bool, gleam: float):
	if run.size() < 3:
		return
	(over if front else behind).strip(run, widths, 2.2, 3.2 if front else 0.0, Umbra.VOID, true)
	if front and gleam > 0.02:
		over.strip(run, Umbra.lens(run.size(), 3.4 * gleam), 0.0, 0.0, Umbra.PALE)


# Black flame bursts out from under the cloak as it is thrown open, and stands along the
# floor before it like a wall.
const FLAMES := 11
const WALL := [[-168, 150, -0.42], [-136, 200, -0.24], [-104, 130, -0.12], [-58, 88, 0.04], [-4, 76, 0.14], [48, 96, 0.22], [98, 128, 0.32], [144, 92, 0.44]]


func flare():
	var burst := cursor - 21.0
	var spent := smoothstep(36.0, 52.0, cursor)
	var heart := trunk(0.52)
	for i in WALL.size():
		var it: Array = WALL[i]
		var up := smoothstep(0.0, 1.0, (burst - 1.0 - 0.35 * absf(i - 2.0)) / 5.0)
		var height: float = it[1] * 1.15 * up * (1.0 - spent) * (1.0 + 0.10 * sin(clock * 7.0 + i * 2.0))
		over.tongue(Vector2(it[0], FEET + 10.0 + 4.0 * (i % 2)), -PI * 0.5 + it[2], height, 13.0 + height * 0.09, clock, 0.5 * signf(it[2] + 0.02), i * 1.9)
	if burst <= 0.0:
		return
	for i in FLAMES:
		var k := (i * 4) % FLAMES
		var s := k / (FLAMES - 1.0)
		var grown := clampf((burst - 0.22 * (i % 4)) / 5.0, 0.0, 1.0)
		grown = 1.0 + 2.4 * pow(grown - 1.0, 3.0) + 1.4 * pow(grown - 1.0, 2.0)
		var way := lerpf(-PI * 1.06, PI * 0.06, s)
		var length := (270.0 + 110.0 * absf(sin(k * 2.3 + 0.5))) * grown * (1.0 - spent)
		behind.tongue(heart + Vector2(0, 40) + Vector2.from_angle(way) * 26.0, way, length, 34.0 * (1.0 - 0.6 * spent), clock, 0.75 * (-1.0 if s > 0.5 else 1.0), k * 1.7)
	behind.scraps(heart, burst / FPS - 0.1, 18, 400.0, 34.0, -PI * 1.1, PI * 0.1, 0.85, 3)
