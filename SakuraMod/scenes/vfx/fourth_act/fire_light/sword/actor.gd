extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const Chain := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/chain.gd")
const EDGE := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/edge.gdshader")
const ARC := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/arc.gdshader")
const SCALE := 46.0
# Heights on the blade: its point and its guard.
const POINT := -4.6
const GUARD := 2.5
# What the point goes through on a target, and how long before the contact it does so, in frames.
const HEART := Vector2(0, -18)
const EARLY := 0.45
# Marks baked into the GLB for a blade that stopped short of its target. The rig draws its own.
const HIDDEN := ["Cinders", "Reversal", "Starpoints"]
const FINE := 4
# Every arc: its clip, the frames between which the edge draws it, those in which it goes out, its contact and its
# width.
const ARCS := [["Slash", 15.0, 20.6, 19.5, 26.0, 17, 104.0], ["DoubleCut", 12.6, 17.0, 15.5, 21.0, 14, 78.0], ["DoubleCut", 24.6, 30.0, 28.0, 33.5, 26, 78.0]]
# Off the place from which the point goes through the target: the frame, and how far. Past the last target,
# Slash goes on for BEYOND and comes home over their heads from RISE on.
const STANCES := {
	"Slash": [[10, Vector2(330, -30)], [15, Vector2(250, -40)], [16, Vector2(170, -30)], [17, Vector2.ZERO]],
	"DoubleCut": [[8, Vector2(230, -10)], [12, Vector2(150, -20)], [13, Vector2(90, -10)], [14, Vector2.ZERO], [15, Vector2(-10, 0)],
		[17, Vector2(-130, 10)], [20, Vector2(-60, 0)], [24, Vector2(130, 0)], [25, Vector2(90, 0)], [26, Vector2.ZERO], [28, Vector2(-14, 0)],
		[30, Vector2(-130, -10)]],
}
const BEYOND := 330.0
const PASSED := 20.5
const RISE := 26.5
const HOME := {"Slash": 41.0, "DoubleCut": 45.0}

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/Sword.glb").instantiate()
var skeleton: Skeleton3D
var guard := 0
var steel := ShaderMaterial.new()
var pearl := ShaderMaterial.new()
var lacquer := ShaderMaterial.new()
var target := Vector2.ZERO
# The far side of everyone the blow falls on.
var farthest := INF
var fall_start := Vector2.ZERO
var shadow := Sprite2D.new()
var arcs: Array[MeshInstance2D] = []
# The guard bone of both attacks, FINE times a frame.
var swings: Dictionary[String, Array] = {}
var chain := Chain.new()
# Blocks fed to the blade since it last struck; `spent` once the blow is over.
var fed := 0
var spent := false
var heat := 0.0
var clock := 0.0


func _ready():
	contacts["Slash"] = [17]
	contacts["DoubleCut"] = [14, 26]
	skeleton = model.get_node("Sword/Skeleton3D")
	guard = skeleton.find_bone("Guard")
	for mat in [steel, pearl, lacquer]:
		mat.shader = EDGE
	steel.set_shader_parameter("blade", true)
	lacquer.set_shader_parameter("polished", true)
	for obj in model.find_children("*", "MeshInstance3D"):
		if HIDDEN.any(func(mark): return mark in obj.name):
			obj.hide()
			continue
		for i in obj.mesh.get_surface_count():
			match obj.mesh.surface_get_material(i).resource_name:
				"Enamel": obj.set_surface_override_material(i, pearl)
				"Crystal", "Contour": obj.set_surface_override_material(i, lacquer)
				"Steel": obj.set_surface_override_material(i, steel)
	for behind in [chain.lines, chain.rear]:
		behind.show_behind_parent = true
		add_child(behind)
	mount(model, Vector2i(1152, 864), 12.0, SCALE)
	shadow.texture = preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")
	shadow.show_behind_parent = true
	shadow.hide()
	add_child(shadow)
	move_child(shadow, 0)
	for i in ARCS.size():
		var arc := MeshInstance2D.new()
		arc.mesh = ArrayMesh.new()
		arc.material = ShaderMaterial.new()
		arc.material.shader = ARC
		arc.material.set_shader_parameter("seed", i + 1.0)
		arc.hide()
		add_child(arc)
		arcs.append(arc)
	add_child(chain)
	survey()
	begin("Idle")


# The clips are short: play both attacks once to learn the way the blade takes.
func survey():
	for action in STANCES:
		var poses := []
		player.play(action, 0.0)
		for i in int(player.current_animation_length * FPS) * FINE + 1:
			player.seek(i / FPS / FINE)
			player.advance(0.0)
			poses.append(guard_pose())
		swings[action] = poses


func guard_pose() -> Transform3D:
	return skeleton.get_bone_global_pose(guard) * skeleton.get_bone_global_rest(guard).affine_inverse()


# A height on the blade in the picture's plane.
static func on_blade(pose_: Transform3D, height: float) -> Vector2:
	var p := pose_ * Vector3(0, height, 0)
	return Vector2(p.x, -p.y) * SCALE


func on_swing(action: String, frame: float, height: float) -> Vector2:
	var poses := swings[action]
	var at := clampf(frame * FINE, 0.0, poses.size() - 1.001)
	return on_blade(poses[int(at)], height).lerp(on_blade(poses[int(at) + 1], height), at - int(at))


func face(points: PackedVector2Array, _feet: PackedVector2Array):
	farthest = INF
	for point in points:
		farthest = minf(farthest, to_local(point).x)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	# Reactive block and thorns must not interrupt a pending blow or strand the
	# blade next to the player. The standee still flashes for each hit.
	if action in ["Charge", "Hit"] and (limit >= 0 or not body.position.is_zero_approx()):
		return false
	if action == "Charge" and clip == action and cursor < 14.0:
		return true
	if action == "Death" and clip != "Death":
		fall_start = body.position
	if not super.begin(action, aim):
		return false
	target = to_local(aim) if aim != Vector2.ZERO else Vector2.ZERO
	return true


# A player gained block for the `count`th time since the last blow: that chain bursts.
func unchain(count: int):
	fed = count
	spent = false
	for band in mini(count, Chain.BANDS):
		chain.snap(band, blade_frame())


# The blow is over. The chains wind on again as soon as the blade is home.
func rebind():
	fed = 0
	spent = true


func strength() -> float:
	return minf(float(fed) / Chain.BANDS, 1.0)


func _process(delta: float):
	clock += delta
	if clip not in STANCES:
		spent = false
		for band in range(fed, Chain.BANDS):
			if not chain.is_tied(band) and clip != "Death":
				chain.tie(band, 0.1 + 0.12 * (Chain.BANDS - 1 - band))
	elif cursor >= STANCES[clip][0][0] - 6.0:
		chain.slip()
	# What is in the edge stays there until the blow has run its course.
	if not spent:
		heat = move_toward(heat, strength(), delta * (6.0 if strength() > heat else 1.6))
	if clip == "Death" and cursor >= 23.0:
		for band in Chain.BANDS:
			chain.snap(band, blade_frame(), true)
	# The hilt has finished bouncing. Keep the last viewport texture in the room.
	if clip == "Death" and cursor + delta * FPS >= 44.0:
		pose(44.0)
		chain.clear()
		dress(0.0)
		set_process(false)
		return
	super._process(delta)
	dress(delta)


func dress(delta: float):
	var frame := blade_frame()
	chain.step(delta, frame, clip == "Death" and cursor >= 23.0)
	chain.paint_on(frame, heat)


# The blade's own plane, x across and y down to its point, as it lies in the room now.
func blade_frame() -> Transform2D:
	var now := guard_pose()
	var middle := on_blade(now, 0.0)
	var down := on_blade(now, -1.0) - middle
	var along := down / SCALE
	var across := -along.orthogonal().normalized()
	return body.transform.scaled_local(Vector2.ONE / body.scale) * Transform2D(across, along, middle)


# Where the body stands, off its place. Only the live sprite moves: slot, intent and hitbox stay.
func lunge(frame: float) -> Vector2:
	if target == Vector2.ZERO or not STANCES.has(clip):
		return Vector2.ZERO
	var stances: Array = STANCES[clip]
	var strike := strike_at(contacts[clip][0])
	if clip == "DoubleCut":
		strike = strike.lerp(strike_at(contacts[clip][1]), smoothstep(17, 24, frame))
	if frame <= stances[0][0]:
		return (strike + stances[0][1]) * smoothstep(stances[0][0] - 6.0, stances[0][0], frame)
	var place := strike + stance(frame)
	var leave: float = stances[-1][0]
	if clip == "Slash":
		# Through everyone, and a little further while it comes to rest.
		var end := Vector2(minf(farthest, target.x) - BEYOND - target.x, 26)
		place += end * (0.94 * ease_out(inverse_lerp(17.0, PASSED, frame)) + 0.06 * smoothstep(PASSED, RISE, frame))
		leave = RISE
	var home := clampf(inverse_lerp(leave, HOME[clip], frame), 0.0, 1.0)
	home = home * home * (3.0 - 2.0 * home)
	if clip == "Slash":
		return place.bezier_interpolate(Vector2(place.x, -670), Vector2(place.x * 0.35, -670), Vector2.ZERO, home)
	return place * (1.0 - home)


func strike_at(hit: float) -> Vector2:
	return target + HEART - on_swing(clip, hit - EARLY, POINT) - stance(hit - EARLY)


func stance(frame: float) -> Vector2:
	var stances: Array = STANCES[clip]
	for i in stances.size() - 1:
		if frame <= stances[i + 1][0]:
			return (stances[i][1] as Vector2).lerp(stances[i + 1][1], clampf(inverse_lerp(stances[i][0], stances[i + 1][0], frame), 0.0, 1.0))
	return stances[-1][1]


static func ease_out(k: float) -> float:
	return 1.0 - pow(1.0 - clampf(k, 0.0, 1.0), 2.0)


# Slash does not stop in its target: the clip's held frames are run through while the body passes.
func hurried(frame: float) -> float:
	if clip != "Slash" or frame <= 17.0:
		return frame
	if frame < 19.0:
		return lerpf(17.0, 20.6, (frame - 17.0) / 2.0)
	return lerpf(20.6, 25.0, clampf((frame - 19.0) / 6.0, 0.0, 1.0)) if frame < 25.0 else frame


func pose(frame: float):
	super.pose(frame)
	if clip == "Slash" and frame > 17.0 and frame <= 25.5:
		player.seek(hurried(frame) / FPS)
		player.advance(0.0)
	var glow := 0.0
	var gleam := -1.0
	var dead := 0.0
	body.position = lunge(frame)
	body.rotation = 0.0
	if clip == "Slash":
		# Once over on its way home.
		body.rotation = TAU * smoothstep(RISE, HOME["Slash"] - 1.0, frame)
	if clip == "Charge":
		glow = smoothstep(0, 8, frame) * (1.0 - smoothstep(17, 30, frame))
		gleam = 1.0 - frame / 9.0
	elif clip == "Death":
		dead = smoothstep(3, 15, frame)
		body.position = fall_start * (1.0 - smoothstep(0, 10, frame))
		var tilt := smoothstep(20, 26, frame)
		shadow.visible = frame > 6.0
		shadow.position = body.position + Vector2(-94.0 * tilt, 234.0)
		shadow.scale = Vector2(lerpf(90, 690, tilt), 25) / shadow.texture.get_size()
		shadow.modulate = Color(0.03, 0.02, 0.08, 0.76 * smoothstep(6, 11, frame))
	elif contacts.has(clip):
		for hit in contacts[clip]:
			var age: float = frame - hit
			if absf(age) <= 2.0:
				gleam = 0.85 - age * 0.56
	steel.set_shader_parameter("fire", maxf(smoothstep(0.0, Steel.KINDLED, heat) * (1.0 - dead), glow * 0.6))
	steel.set_shader_parameter("bared", maxf(heat, glow))
	steel.set_shader_parameter("pulse", clock)
	steel.set_shader_parameter("gleam", gleam)
	steel.set_shader_parameter("spent", dead)
	pearl.set_shader_parameter("spent", dead)
	for i in arcs.size():
		draw_arc_of(i, frame)


# Where the point of the blade is in the room.
func point_at(frame: float) -> Vector2:
	return lunge(frame) + on_swing(clip, hurried(frame), POINT)


# A stroke along the way of the point, over the frames it has just gone through. It is as wide as
# a stroke, not as the blade: seen from its own plane a swept blade has corners and no width.
func draw_arc_of(i: int, frame: float):
	var arc := arcs[i]
	var spec: Array = ARCS[i]
	var gone := smoothstep(spec[3], spec[4], frame)
	# The blade is let go at the contact, and not a frame before.
	arc.visible = clip == spec[0] and target != Vector2.ZERO and frame >= spec[5] and gone < 1.0
	if not arc.visible:
		return
	var head := minf(frame, spec[2])
	const CUTS := 56
	var way := PackedVector2Array()
	for k in CUTS + 1:
		way.append(point_at(lerpf(spec[1], head, float(k) / CUTS)))
	for smoothing in 10:
		var before := way.duplicate()
		for k in range(1, CUTS):
			way[k] = (before[k - 1] + before[k] + before[k + 1]) / 3.0
	var run := PackedFloat32Array([0.0])
	for k in CUTS:
		run.append(run[k] + way[k].distance_to(way[k + 1]))
	# Its bright edge is the one away from the hilt, all along: the way never doubles back.
	var hilt := on_swing(clip, spec[5], GUARD) - on_swing(clip, spec[5], POINT)
	var turn := -1.0 if (point_at(spec[5]) - point_at(spec[5] - 0.5)).orthogonal().dot(hilt) < 0.0 else 1.0
	var vertices := PackedVector2Array()
	var uvs := PackedVector2Array()
	for k in CUTS + 1:
		var u := run[k] / maxf(run[CUTS], 1.0)
		var side := (way[mini(k + 1, CUTS)] - way[maxi(k - 1, 0)]).orthogonal().normalized() * turn
		var wide: float = spec[6] * lerpf(1.0, 1.25, heat) * pow(sin(PI * pow(u, 0.85)), 0.8)
		for v in [0.0, 1.0]:
			vertices.append(way[k] + side * wide * (0.75 - v))
			uvs.append(Vector2(u, v))
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_TEX_UV] = uvs
	arc.mesh.clear_surfaces()
	arc.mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLE_STRIP, arrays)
	arc.material.set_shader_parameter("spent", gone)
	Steel.paint(arc.material, heat)


# The gash lies along the way the blade goes through the target.
func style_impact(effect: Node2D):
	if not STANCES.has(clip) or limit < 0:
		return
	var hit := float(limit + 1)
	var way := point_at(hit) - point_at(hit - EARLY * 2.0)
	effect.set("heat", heat)
	effect.set("angle", way.angle())


func cast_contact() -> float:
	return windup_seconds() - 1.0 / FPS if contacts.has(clip) else -1.0


func persists_after_death() -> bool:
	return true
