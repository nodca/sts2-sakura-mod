extends Node2D

const FOOT := Vector2(0, 292)
const SPAN = 28.625
const RES = 768
const START = {
	"Idle": 0, "HeavyStrike": 15, "ColdBlow": 14, "IceFormation": 6, "Hit": 4, "Death": 6
}
const SWEEP = {
	"ColdBlow": Vector2(7, 38),
	"IceFormation": Vector2(13, 33),
	"Hit": Vector2(2, 11),
	"Death": Vector2(9, 14)
}
var fast_cast := false
var model: Node3D = (
	preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/Freeze.glb").instantiate()
)
var player: AnimationPlayer = model.get_node("AnimationPlayer")
var ice := ShaderMaterial.new()
var viewport: SubViewport
var fracture: SubViewport
var pieces: Node3D
var crumble: AnimationPlayer
var rime := ShaderMaterial.new()
var clip = "Idle"
var cursor = 0.
var target := Vector2.ZERO
var body := Sprite2D.new()
var front := Node2D.new()
var shown := -1
var limit = -1
var next_hit = 0
var shattered = false


func make_view(scene: Node3D):
	var v := SubViewport.new()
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
	return v


func _ready():
	var standee := get_parent() as Sprite2D
	scale = Vector2.ONE * (234.0 / FOOT.y) / standee.scale
	add_child(body)
	add_child(front)
	# The live camera spans the same 816 stage units as the authored FX coordinates.
	body.scale = Vector2.ONE * 816.0 / RES
	viewport = make_view(model)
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
	fracture = make_view(pieces)
	fracture.render_target_update_mode = SubViewport.UPDATE_DISABLED
	crumble = pieces.get_node("AnimationPlayer")
	crumble.speed_scale = 0.
	crumble.play("Shatter")
	rime.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/fracture.gdshader")
	rime.set_shader_parameter("frozen", viewport.get_texture())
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
		viewport.render_target_update_mode = SubViewport.UPDATE_ONCE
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
		body.texture = viewport.get_texture()
	var f = minf(cursor, 17.) if clip == "Death" else cursor
	var progress = smoothstep(0., 96., f)
	if SWEEP.has(clip):
		var window: Vector2 = SWEEP[clip]
		progress = clampf((f - window.x) / window.y, 0., 1.)
	ice.set_shader_parameter("sweep", -14. + 36. * progress)
	if int(frame) != shown:
		shown = int(frame)
		display_fx(shown)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if clip == "Death" or (action == "Hit" and limit >= 0):
		return false
	clip = action
	target = to_local(aim)
	shown = -1
	next_hit = 0
	limit = {"HeavyStrike": 23, "ColdBlow": 23, "IceFormation": 34}.get(action, -1)
	pose(START[action])
	return true


func contact(index: int):
	if index != next_hit or limit < 0:
		return false
	next_hit += 1
	var frame = limit + 1
	limit = frame + 11 if clip == "HeavyStrike" and next_hit < 4 else -1
	pose(frame)
	return true


func finish():
	if limit >= 0:
		begin("Idle")


func _process(dt):
	# A blocked hit can resolve within 0.25 s. Hold before the following strike.
	var rate = 2. if clip == "HeavyStrike" and next_hit > 0 and limit >= 0 else 1.
	var f = cursor + dt * 24. * rate
	if limit >= 0:
		f = minf(f, limit)
	if f >= player.current_animation_length * 24.:
		if clip == "Death":
			hide()
			set_process(false)
		else:
			begin("Idle")
	elif f != cursor:
		pose(f)


func display_fx(frame: int):
	for child in front.get_children():
		child.free()
	match clip:
		"HeavyStrike":
			for j in 4:
				var d := frame - (24 + 12 * j)
				if d >= -3 and d <= 3:
					var goal := target + (Vector2(260, -330) if j % 2 == 0 else Vector2(120, -380))
					trace(front, ANCHORS[j], goal, (d + 3) / 3.0, j == 3, j)
		"ColdBlow":
			if frame >= 14 and frame < 44:
				gust(front, MOUTH[frame - 14], target, frame)
		"IceFormation":
			if frame >= 35:
				rampart(front, FOOT + Vector2(-240, -12), frame - 35)
		"Death":
			if frame >= 18:
				scatter(front, Vector2.ZERO, frame - 24)


const ANCHORS := [
	Vector2(-42.87, -241.39),
	Vector2(-109.67, -204.45),
	Vector2(-98.71, -159.33),
	Vector2(-30.22, -245.64),
]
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


func gust(layer, start: Vector2, goal: Vector2, t: float):
	var strength := window(t, 16, 21, 35, 43)
	var head := clampf((t - 19.) / 5., 0., 1.05)
	var tail := smoothstep(35., 43., t)
	var axis := start.direction_to(goal)
	var normal := axis.orthogonal()
	dot(layer, "smoke", start, 104, PALE, .27 * strength)
	# A single soft plume. Its leading edge reaches the actual target on frame 24.
	for j in 27:
		var u := (j + fposmod(t * 2.33, 1.)) / 26.
		if u > head or u < tail:
			continue
		var p := start.lerp(goal, u) + normal * (5. + 24. * u) * sin(u * 8. - t * .36)
		var width := 109. + 182. * u
		dot(layer, "smoke", p, width, ICE, .18 * strength, axis.angle(), .36 + .30 * u)
		dot(layer, "smoke", p, width * .76, PALE, .12 * strength, axis.angle(), .22)
	for j in 14:
		var u := fposmod(t * .114 + j * .383, 1.12)
		if u > head or u < tail:
			continue
		var p := start.lerp(goal, u) + normal * (11. + 61. * u) * sin(j * 5.1 + t * .25)
		line(layer, [p, p - axis * (23. + 6. * (j % 5))], 2.6, PALE, .67 * strength)
		dot(layer, "dot", p, 11., PALE, .73 * strength)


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


func trace(layer, start: Vector2, end: Vector2, t: float, finale: bool, j: int):
	var a = start + Vector2(-180, -210 if j % 2 == 0 else -300)
	var b = end + Vector2(130, -150)
	var flow = CanvasItemMaterial.new()
	flow.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	var head := clampf(t, 0, 1)
	var tail := clampf(t - .92, 0, 1)
	var alpha := 1. - smoothstep(.94, 1.66, t)
	if alpha == 0:
		return
	var end_point := start.bezier_interpolate(a, b, end, head)
	var factor := 1.45 if finale else 1.
	for k in 4:
		var l := Line2D.new()
		l.material = flow
		l.width = [30., 10., 4., 2.0][k] * factor
		l.default_color = Color(.36, .75, 1., [.12, .41, .98, .8][k] * alpha)
		l.width_curve = Curve.new()
		l.width_curve.add_point(Vector2(0, 0))
		l.width_curve.add_point(Vector2(.74, .95))
		l.width_curve.add_point(Vector2(1, 0))
		for q in 32:
			var u := lerpf(tail, head, q / 31.)
			var p := start.bezier_interpolate(a, b, end, u)
			if k == 3:
				p.y += sin(u * PI) * 18.
			l.add_point(p)
		layer.add_child(l)
	for key in ["glow", "star"]:
		var tex = load("res://SakuraMod/images/vfx/fourth_act/common/" + key + ".png")
		var node = sprite(
			layer, tex, end_point, (160. if key == "glow" else 76.) / tex.get_width() * factor
		)
		node.modulate = Color(.61, .9, 1., alpha * (.8 if key == "star" else .53))
		node.material = flow
		node.rotation = t * .58


func facet(layer, points, colors, alpha):
	var poly := Polygon2D.new()
	poly.polygon = PackedVector2Array(points)
	poly.vertex_colors = PackedColorArray(colors)
	poly.modulate.a = alpha
	layer.add_child(poly)


func rampart(layer, origin: Vector2, t: float):
	var ice_dark = Color("214998")
	var mid = Color("348bd9")
	var rim = Color("bbfaff")
	var low = Color("63cfff")
	for spec in [
		[-24, 0, -111, 346, 45, 0],
		[39, -3, 75, 446, 48, 2],
		[-4, 8, -21, 541, 60, 4],
		[56, 9, 125, 278, 45, 6],
		[-48, 12, -151, 211, 39, 7]
	]:
		var u := t - float(spec[5])
		if u <= 0:
			continue
		var a := window(u, 0., 1.5, 22. - spec[5] * .4, 33. - spec[5] * .4)
		if a < .001:
			continue
		var up := (1. - pow(maxf(0., 1. - u / 6.), 3.)) * (1. - .07 * smoothstep(19., 31., u))
		var base := origin + Vector2(spec[0], spec[1])
		var h := Vector2(spec[2], -spec[3]) * up * .8
		var r := h.normalized().orthogonal() * float(spec[4])
		var cap := base + h
		var a1 := base + h * .68 + r * .95
		var a2 := base + h * .76 - r * .88
		var core := base + h * .55 - r * .16
		var floor_l := base + r * .59
		var floor_r := base - r * .63
		var cut := base + h * .26 + r * .78
		facet(layer, [floor_l, cut, core, base], [ice_dark, mid, low, ice_dark], a)
		facet(layer, [cut, a1, core], [mid, rim, low], a)
		facet(layer, [core, base, floor_r, a2], [mid, low, ice_dark, mid], a)
		facet(layer, [a1, cap, core], [low, Color.WHITE, rim], a)
		facet(layer, [core, cap, a2], [low, rim, mid], a)
		line(layer, [floor_l, cut, a1, cap, a2, floor_r], 2.2, ICE, a * .8, false)
		line(layer, [base, core, cap], 3.8, PALE, a * .66)
		line(layer, [a1, cap, a2], 5., PALE, a * .83)
		dot(layer, "smoke", base, 222., ICE, a * .19, 0, .36)


func windup_seconds() -> float:
	return (limit + 1 - cursor) / 24.0


func cast_contact() -> float:
	return -1.0


func launch_origin() -> Variant:
	return null


func owns_travel() -> bool:
	return false


func owns_impact() -> bool:
	return false


func owns_cues() -> bool:
	return true


func cue_resource(action: String, contact_index: int) -> String:
	if action == "Hit":
		return ""
	var cue := action if contact_index < 0 else "%s%d" % [action, contact_index + 1]
	return "res://SakuraMod/sfx/fourth_act/freeze/%s.ogg" % cue


func persists_after_death() -> bool:
	return false


func style_impact(effect: Node2D):
	if clip != "ColdBlow":
		return
	for part in ["Ring", "RingB", "Glints", "Flash"]:
		var item := effect.get_node_or_null(part) as CanvasItem
		if item:
			item.hide()
	effect.modulate = Color(1.0, 1.0, 1.0, 0.65)
