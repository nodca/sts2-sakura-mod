extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Crystal := preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/crystal.gd")
const LanceHit := preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/lance_hit.gd")
const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const FOOT := Vector2(0, 292)
# The effects are laid out in room units, in which her feet are here.
const FEET := Vector2(0, 234)
const SPAN = 28.625
const RES = 768
const START = {
	"Idle": 0, "HeavyStrike": 8, "ColdBlow": 8, "IceFormation": 6, "Hit": 4, "Death": 6
}
const SWEEP = {
	"ColdBlow": Vector2(7, 38),
	"IceFormation": Vector2(13, 33),
	"Hit": Vector2(2, 11),
	"Death": Vector2(9, 14)
}
var model: Node3D = (
	preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/Freeze.glb").instantiate()
)
var ice := ShaderMaterial.new()
var fracture: SubViewport
var pieces: Node3D
var crumble: AnimationPlayer
var rime := ShaderMaterial.new()
var skeleton: Skeleton3D = model.get_node("Skeleton3D")
var tail := skeleton.find_bone("30_Caudal peduncle")
# Where the target's body is, in the rig's own space and in room units.
var target := Vector2(-750, 0)
var prey := target * FEET.y / FOOT.y
var stage := Node2D.new()
var wall := Crystal.new()
var ready_ice := Crystal.new()
var ice_air := Crystal.new()
var breath := Brush.new()
var front := Node2D.new()
var shown := -1
var shattered = false


func make_view(v: SubViewport, scene: Node3D):
	v.size = Vector2i(RES, RES)
	v.transparent_bg = true
	v.own_world_3d = true
	v.msaa_3d = Viewport.MSAA_4X
	v.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(v)
	v.add_child(scene)
	var camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = SPAN
	camera.position.z = 30
	v.add_child(camera)
	camera.current = true


func _ready():
	contacts["HeavyStrike"] = [24, 36, 48, 60]
	contacts["ColdBlow"] = [24]
	contacts["IceFormation"] = [35]
	blend = 0.0
	player = model.get_node("AnimationPlayer")
	var standee := get_parent() as Sprite2D
	scale = Vector2.ONE * (234.0 / FOOT.y) / standee.scale
	add_child(body)
	add_child(front)
	stage.scale = Vector2.ONE * FOOT.y / FEET.y
	# The lances wait behind her back.
	ready_ice.scale = stage.scale
	add_child(ready_ice)
	move_child(ready_ice, 0)
	add_child(stage)
	breath.tint = COLD
	breath.samples = 40
	# What crosses the room passes before whoever stands there; her wall stays under her UI.
	breath.z_index = 1
	ice_air.z_index = 1
	for layer in [wall, breath, ice_air]:
		stage.add_child(layer)
	# The live camera spans the same 816 stage units as the authored FX coordinates.
	body.scale = Vector2.ONE * 816.0 / RES
	make_view(view, model)
	ice.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/glacier.gdshader")
	model.get_node("Skeleton3D/Ice").material_override = ice
	player.speed_scale = 0.
	begin("Idle")
	# Keep the native bounds and the existing material driver's charge/hit uniforms.
	body.material = standee.material
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("texel_scale", .34 * RES / 816.)
	standee.material = null
	standee.self_modulate.a = 0.


func prepare_fracture():
	if fracture:
		return
	pieces = preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/Shatter.glb").instantiate()
	fracture = SubViewport.new()
	make_view(fracture, pieces)
	fracture.render_target_update_mode = SubViewport.UPDATE_DISABLED
	crumble = pieces.get_node("AnimationPlayer")
	crumble.speed_scale = 0.
	crumble.play("Shatter")
	rime.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/fracture.gdshader")
	rime.set_shader_parameter("frozen", view.get_texture())
	pieces.get_node("Skeleton3D/Shards").material_override = rime


func sample_curve(points: Array, f: float):
	for j in range(1, points.size()):
		if f <= points[j].x:
			return lerpf(points[j - 1].y, points[j].y, smoothstep(points[j - 1].x, points[j].x, f))
	return points.back().y


# Seek from the combat clock. Hold the frozen viewport as a texture while the
# second skeleton moves its shards, without copying pixels back to the CPU.
func pose(frame: float):
	cursor = frame
	var t := frame / 24.
	if player.current_animation != clip:
		player.play(clip)
	if not shattered:
		player.seek(t, true)
		view.render_target_update_mode = SubViewport.UPDATE_ONCE
	if clip == "Death" and frame >= 18.:
		if not shattered:
			prepare_fracture()
			shattered = true
		fracture.render_target_update_mode = SubViewport.UPDATE_ONCE
		body.texture = fracture.get_texture()
		crumble.seek(t, true)
		rime.set_shader_parameter(
			"split",
			sample_curve(
				[
					Vector2(17, -.06),
					Vector2(19, .02),
					Vector2(22, .065),
					Vector2(24, .115),
					Vector2(32, .04),
					Vector2(44, .15)
				],
				cursor
			)
		)
		rime.set_shader_parameter(
			"bleach",
			sample_curve(
				[
					Vector2(17, 0),
					Vector2(20, .16),
					Vector2(22, .39),
					Vector2(24, .98),
					Vector2(26, .52),
					Vector2(33, .12),
					Vector2(48, .81)
				],
				cursor
			)
		)
	else:
		body.texture = view.get_texture()
	var f = minf(cursor, 17.) if clip == "Death" else cursor
	var progress = smoothstep(0., 96., f)
	if SWEEP.has(clip):
		var window: Vector2 = SWEEP[clip]
		progress = clampf((f - window.x) / window.y, 0., 1.)
	ice.set_shader_parameter("sweep", -14. + 36. * progress)
	paint(frame)
	if int(frame) != shown:
		shown = int(frame)
		display_fx(shown)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
		prey = stage.to_local(aim)
	shown = -1
	pose(START[action])
	return true


func display_fx(frame: int):
	for child in front.get_children():
		child.free()
	if clip == "Death" and frame >= 18:
		scatter(front, Vector2.ZERO, frame - 24)


# Seconds an attack waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, (limit - START[clip]) / FPS - 0.05) if clip in ["HeavyStrike", "ColdBlow"] else -1.0


func paint(frame: float):
	wall.wipe()
	ready_ice.wipe()
	ice_air.wipe()
	breath.wipe(frame / FPS)
	match clip:
		"HeavyStrike": lances(frame)
		"ColdBlow": cold(frame)
		"IceFormation": rampart(frame)
	wall.done()
	ready_ice.done()
	ice_air.done()
	breath.done()


# Four lances break out of the fan of her tail, wheel round to face the target and go one by
# one, each with a toss of her head. LanceHit plants them where these end.
const FLIGHT := 5.0
const FAN := [-0.62, -0.18, 0.26, -1.06]


func lances(frame: float):
	var at := skeleton.get_bone_global_pose(tail).origin
	var root := Vector2(at.x, -at.y) * 816.0 / SPAN * FEET.y / FOOT.y
	var last := LanceHit.LAST
	for i in LanceHit.PLANTS.size():
		var contact: float = contacts["HeavyStrike"][i]
		if frame >= contact:
			continue
		var plant: Vector4 = LanceHit.PLANTS[i]
		var axis := Crystal.up(plant.y)
		var full := plant.z + LanceHit.BURIED * (0.0 if i == last else 1.0)
		var grown := smoothstep(8.0 + 1.5 * i, 15.0 + 1.5 * i, frame)
		var out := Vector2.from_angle(FAN[i])
		var hang := root + out * (135.0 + 60.0 * grown) + Vector2(0, 7.0 * sin(frame * 0.3 + i * 1.7))
		var goal := Vector2(prey.x + plant.x, FEET.y) - axis * LanceHit.BURIED
		if i == last:
			goal = Vector2(prey.x, FEET.y) + LanceHit.CHEST - axis * LanceHit.BURIED
		var aim := hang.direction_to(goal)
		var turned := smoothstep(14.0 + i, 20.0 + i, frame)
		var heading := Vector2.from_angle(lerp_angle(out.angle(), aim.angle(), turned))
		var u := pow(clampf((frame - contact + FLIGHT) / FLIGHT, 0.0, 1.0), 1.3)
		# It hangs by its middle, at a share of its size, and is whole once it flies.
		var size := lerpf(0.62, 1.0, u) * grown
		var tip := hang + heading * full * size * 0.5
		if u > 0.0:
			# Up over her head, then down along its own length.
			var over := root + Vector2(70, -400)
			var down := goal + axis * hang.distance_to(goal) * 0.4
			var path := PackedVector2Array()
			for j in 33:
				path.append(tip.bezier_interpolate(over, down, goal, j / 32.0))
			heading = heading.slerp(path[mini(floori(u * 32.0), 31)].direction_to(path[mini(floori(u * 32.0), 31) + 1]), smoothstep(0.0, 0.3, u))
			tip = tip.bezier_interpolate(over, down, goal, u)
			breath.stroke(path, maxf(0.12, u - 0.5), u * 0.94, 9.0 + 0.35 * plant.w, 0.9, 0.7, 0.7)
		var ice_layer := ice_air if u > 0.0 else ready_ice
		ice_layer.flash = 0.7 * (1.0 - smoothstep(0.75, 1.0, grown))
		ice_layer.lance(tip, heading, full * size, plant.w * lerpf(0.72, 1.0, u) * grown)


# She draws the cold in, then breathes it out along the floor, which freezes under it. The
# head of it reaches the target on the contact, where frost_bloom.gd takes over.
const COLD: Dictionary[StringName, Color] = {
	&"ice": Color(0.84, 0.98, 1.0), &"cyan": Color(0.42, 0.80, 1.0), &"deep": Color(0.14, 0.42, 0.88)
}
const TRAIL := 12


func cold(frame: float):
	var k := clampf(frame - 14.0, 0.0, MOUTH.size() - 1.0)
	var mouth: Vector2 = MOUTH[floori(k)].lerp(MOUTH[ceili(k)], k - floorf(k)) * FEET.y / FOOT.y
	# In.
	for i in 5:
		var t := (frame - 8.0 - i * 1.1) / 7.0
		if t > 0.0 and t < 1.0:
			var way := Vector2.from_angle(PI + (i - 2) * 0.42)
			var path := Brush.curve(mouth + way * (190.0 + 24.0 * (i % 2)), mouth + way.rotated(0.55) * 110.0, mouth)
			breath.stroke(path, t * t, minf(1.0, 0.25 + t * 1.1), 13.0 - i % 2 * 4.0, 1.0, 0.5, 0.6)
	# Out.
	var reach := pow(clampf((frame - 17.0) / 7.0, 0.0, 1.0), 1.2)
	var spent := smoothstep(29.0, 40.0, frame)
	var end := Vector2(prey.x + 60.0, FEET.y - 26.0)
	if reach > 0.0 and spent < 1.0:
		for i in 6:
			var lift := 25.0 * (i - 2.5)
			var wave := sin(frame * 0.55 + i * 1.9)
			var knee := Vector2(lerpf(mouth.x, end.x, 0.30), FEET.y - 30.0 + lift * 0.6)
			var path := PackedVector2Array()
			for j in 41:
				var s := j / 40.0
				var p := mouth.lerp(knee, s).lerp(knee.lerp(end + Vector2(0, lift * 1.5 - 24.0), s), s)
				path.append(p + Vector2(0, sin(s * 9.0 - frame * 0.8 + i * 2.1) * 13.0 * s))
			var lead := reach * (1.0 - 0.05 * (i % 3))
			# Each ribbon is a run of gusts, so the breath moves even while it is held.
			breath.stroke(path, maxf(spent, 0.10 * (i % 3) * reach), lead, (23.0 - 3.5 * absf(i - 2.5) + 3.0 * wave) * (1.0 - 0.6 * spent), 1.0, 0.72, 0.6, 0.35, 1.0 if i < 3 else -1.0)
		# Splinters ride on it.
		for i in 9:
			var s := fposmod(i * 0.381 + frame * 0.085, 1.0)
			if s > reach or s < spent:
				continue
			var at := mouth.lerp(Vector2(lerpf(mouth.x, end.x, 0.30), FEET.y - 30.0), s).lerp(Vector2(lerpf(mouth.x, end.x, 0.30), FEET.y - 30.0).lerp(end, s), s)
			ice_air.shard(at + Vector2(0, (70.0 * sin(i * 2.7) - 20.0) * s), 9.0 + 9.0 * s * absf(sin(i * 1.3)), i + frame * 0.5, i)
	# The floor behind the head of it.
	var from := -120.0
	var to := prey.x + 215.0
	for i in TRAIL:
		var s := i / (TRAIL - 1.0)
		var born := frame - lerpf(18.5, 23.6, s)
		if born <= 0.0:
			continue
		var gone := smoothstep(0.0, 1.0, (frame - 42.0 - 9.0 * s) / 9.0)
		var foot := Vector2(lerpf(from, to, s), FEET.y + (10.0 if i % 2 else -5.0))
		wall.fade = 1.0 - gone
		wall.hoar(foot, 74.0, smoothstep(0.0, 3.0, born), 7, i, 0.7)
		var grow := smoothstep(0.0, 2.2, born) * (1.0 - gone)
		for twin in 2:
			var length := lerpf(52.0, 128.0, s) * (1.0 - 0.42 * twin) * (0.78 + 0.22 * sin(i * 2.4))
			wall.flash = 0.8 * (1.0 - smoothstep(1.0, 5.0, born))
			wall.prism(foot + Vector2(-20.0 * twin, 6.0 * twin), -0.42 - 0.25 * twin + 0.2 * sin(i * 1.7), length * grow, lerpf(10.0, 17.0, s) * (1.0 - 0.25 * twin))
			wall.flash = 0.0


# Her tail scoops the ice out of the floor as she turns over, and on the contact it shoots to
# its full height. Low enough that she shows above it: x, y, lean, length, half width.
const RAMPART := [
	[118, -4, 0.42, 112, 21], [-128, -6, 0.10, 158, 29], [-262, -4, -0.34, 196, 31], [-196, 0, -0.12, 262, 40],
	[-312, 6, -0.62, 118, 23], [92, 8, 0.16, 70, 17], [-156, 10, 0.20, 92, 23], [-236, 12, -0.20, 116, 26], [-284, 16, -0.44, 66, 17]
]


func rampart(frame: float):
	var sunk := smoothstep(57.0, 70.0, frame)
	var spread := smoothstep(14.0, 24.0, frame)
	wall.fade = 1.0 - sunk
	wall.hoar(FEET + Vector2(-190, 6), 215.0, spread, 13, 4)
	wall.hoar(FEET + Vector2(100, 4), 110.0, smoothstep(17.0, 26.0, frame), 8, 1)
	var struck := frame - 34.0
	for i in RAMPART.size():
		var it: Array = RAMPART[i]
		# Nearest the sweep of the tail first.
		var start := 17.0 + 0.9 * ((i * 4) % RAMPART.size())
		var bud := 0.45 * (1.0 - pow(1.0 - clampf((frame - start) / 6.0, 0.0, 1.0), 2.0))
		var shot := clampf((struck - 0.25 * (i % 4)) / 3.2, 0.0, 1.0)
		var full := 1.0 + 2.4 * pow(shot - 1.0, 3.0) + 1.4 * pow(shot - 1.0, 2.0)
		var share := maxf(bud, full if struck > 0.0 else 0.0) * (1.0 - 0.75 * sunk)
		wall.flash = 0.85 * (1.0 - smoothstep(1.0, 7.0, struck)) if struck > 0.0 else 0.0
		wall.prism(FEET + Vector2(it[0], it[1]), it[2], it[3] * share, it[4] * (0.5 + 0.5 * minf(share * 1.6, 1.0)), 0.3 if i % 2 else -0.3)
		wall.flash = 0.0
	if struck > 0.0:
		wall.debris(FEET + Vector2(-200, -60), struck / FPS, 13, 330.0, 22.0, -PI, 0.0, FEET.y + 14.0, 0.7, 11)
		# One gleam runs along the edges once it stands.
		for i in 3:
			var it: Array = RAMPART[[2, 3, 1][i]]
			var t := (struck - 9.0 - 4.0 * i) / 7.0
			if t > 0.0 and t < 1.0:
				wall.gleam(FEET + Vector2(it[0], it[1]) + Crystal.up(it[2]) * it[3] * 0.94, 46.0 * sin(PI * t))


const MOUTH := [
	Vector2(-41.51, -220.28),
	Vector2(-29.60, -231.70),
	Vector2(-24.40, -236.61),
	Vector2(-25.46, -239.81),
	Vector2(-26.59, -242.87),
	Vector2(-88.12, -214.00),
	Vector2(-139.85, -180.86),
	Vector2(-163.68, -167.64),
	Vector2(-186.86, -154.50),
	Vector2(-184.82, -154.85),
	Vector2(-180.70, -156.18),
	Vector2(-176.60, -157.41),
	Vector2(-174.66, -157.45),
	Vector2(-172.77, -157.63),
	Vector2(-168.25, -159.44),
	Vector2(-162.43, -162.05),
	Vector2(-156.61, -164.61),
	Vector2(-152.12, -166.28),
	Vector2(-150.29, -166.21),
	Vector2(-149.39, -164.60),
	Vector2(-147.47, -162.52),
	Vector2(-145.56, -160.46),
	Vector2(-144.68, -158.86),
	Vector2(-138.50, -158.46),
	Vector2(-124.50, -159.15),
	Vector2(-109.96, -159.94),
	Vector2(-103.29, -159.72),
	Vector2(-97.51, -163.55),
	Vector2(-83.50, -173.19),
	Vector2(-68.16, -182.54),
]


func sprite(layer, tex, at, sc):
	var pic := Sprite2D.new()
	pic.texture = tex
	pic.position = at
	pic.scale = Vector2.ONE * sc
	pic.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	layer.add_child(pic)
	return pic


const ART = "res://SakuraMod/images/vfx/fourth_act/common/"
const ICE = Color(.38, .85, 1.)
const PALE = Color(.81, .99, 1.)
var light
var assets := {}


func add_light(n):
	if light == null:
		light = CanvasItemMaterial.new()
		light.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	n.material = light


func window(t: float, a: float, b: float, c: float, d: float) -> float:
	return smoothstep(a, b, t) * (1. - smoothstep(c, d, t))


func dot(layer, key, p, size, col, alpha, ang = 0., ratio = 1.):
	if alpha <= .001 or size < .01:
		return
	if key not in assets:
		assets[key] = load(ART + key + ".png")
	var tex = assets[key]
	var o = sprite(layer, tex, p, float(size) / tex.get_width())
	o.rotation = ang
	o.scale.y *= ratio
	o.modulate = Color(col, alpha)
	add_light(o)


func line(layer, pts, width, col, alpha, taper = true):
	if alpha <= .001:
		return
	var l = Line2D.new()
	l.width = width
	l.default_color = Color(col, alpha)
	if taper:
		var shape = Curve.new()
		shape.add_point(Vector2(0, 0))
		shape.add_point(Vector2(.55, 1.))
		shape.add_point(Vector2(1., 0))
		l.width_curve = shape
	l.points = PackedVector2Array(pts)
	l.antialiased = true
	add_light(l)
	layer.add_child(l)


func flake(layer, p, r, a, ang):
	for j in 6:
		var v = Vector2.from_angle(ang + j * PI / 3) * r
		line(layer, [p, p + v], maxf(1., r * .069), PALE, a, false)
		for d in [-1, 1]:
			line(
				layer,
				[p + v * .55, p + v * .55 + v.rotated(.96 * d) * .31],
				maxf(1., r * .058),
				ICE,
				a,
				false
			)
	dot(layer, "glow", p, r * 2., ICE, a * .52)


func scatter(layer, p: Vector2, t: float):
	var a := window(t, -2, 0, .3, 5)
	dot(layer, "glow", p, 640, ICE, a * .63)
	dot(layer, "star", p, 406, PALE, a, .24)
	dot(layer, "glow", p, 1100, PALE, .54 * a, 0, .063)
	if t < 0:
		return
	for j in 94:
		var u := clampf(t / (15. + j % 16), 0., 1.)
		var v := Vector2.from_angle(j * 2.39996)
		var pt := (
			p + v * (1. - pow(1 - u, 3.)) * (73. + (j * 31) % 291) + Vector2(0, 104 * u * u - 40)
		)
		var w := window(u, .0, .14, .39, 1.)
		dot(
			layer,
			"star" if j % 3 == 0 else "dot",
			pt,
			14. + j % 27,
			PALE,
			w * (.75 + .23 * sin(t * .57 + j)),
			j + .047 * t
		)
		if j % 12 == 0:
			flake(layer, pt, 19. * w, w * .71, t * .042 + j)


func owns_cues() -> bool:
	return true


func cue_resource(action: String, contact_index: int) -> String:
	if action == "Hit":
		return ""
	var cue := action if contact_index < 0 else "%s%d" % [action, contact_index + 1]
	return "res://SakuraMod/sfx/fourth_act/freeze/%s.ogg" % cue


func style_impact(effect: Node2D):
	if effect is LanceHit:
		effect.hit = next_hit
