extends "res://SakuraMod/scenes/vfx/fourth_act/wind/attendant.gd"

const RELEASE := 10
const SCALE := 49.0
const HEIGHT := 12.6
const RES := Vector2i(960, 1260)
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/wind/sleep.png")
const GLOW := preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")
const STAR := preload("res://SakuraMod/images/vfx/fourth_act/common/star.png")
const GOLD := Color("fff0b3")
const LILAC := Color("d1c2ff")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/Sleep.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Sleep/Skeleton3D")
var moon := skeleton.find_bone("Moon")
var trail := PackedVector2Array()
var release_point := Vector2.ZERO
var dream := ShaderMaterial.new()
var fast_cast := false


func _ready():
	contacts["Lullaby"] = RELEASE
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/ink.gdshader")
	dream.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/dream.gdshader")
	dream.set_shader_parameter("portrait", PORTRAIT)
	dream.next_pass = ink
	skeleton.get_node("Dreamer").material_override = dream
	mount(model, RES, HEIGHT, SCALE)


func _process(delta: float):
	super._process(delta * 2.0 if fast_cast and limit >= 0 else delta)


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# In instant mode the blend only settles after contact's final advance(0).
	release_point = moon_position()
	trail.append(release_point)
	return true


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		trail.clear()
	var shine := 0.0
	if clip == "Lullaby":
		shine = smoothstep(3, RELEASE, frame) * (1.0 - smoothstep(14, 24, frame))
		# Trace the actual wand arc, including the blend out of the hovering pose.
		if frame < RELEASE:
			var p := moon_position()
			if trail.is_empty() or p.distance_to(trail[-1]) > 4.0:
				trail.append(p)
	elif clip == "Death":
		dream.set_shader_parameter("fade", smoothstep(21, 37, frame))
		body.self_modulate.a = 1.0 - smoothstep(27, 41, frame)
	dream.set_shader_parameter("sparkle", 0.75 * shine)
	queue_redraw()


func moon_position() -> Vector2:
	var p := skeleton.get_bone_global_pose(moon).origin
	return Vector2(p.x, -p.y) * SCALE


func light(tex: Texture2D, p: Vector2, radius: float, color: Color, alpha: float):
	if alpha > 0.0:
		var size := Vector2.ONE * radius
		draw_texture_rect(tex, Rect2(p - size, 2.0 * size), false, Color(color, alpha))


func _draw():
	if clip == "Lullaby":
		draw_lullaby()
	elif clip == "Death" and cursor >= 20.0:
		draw_farewell()


func draw_trail(wake: float):
	var last := trail.size() - 1
	if last < 2 or wake <= 0.0:
		return
	var arc := PackedVector2Array()
	var colors := PackedColorArray()
	for i in last:
		var steps := ceili(trail[i].distance_to(trail[i + 1]) / 10.0)
		for j in steps:
			var u := float(j) / steps
			var p := trail[i].cubic_interpolate(
				trail[i + 1], trail[maxi(0, i - 1)], trail[mini(last, i + 2)], u
			)
			arc.append(p)
			colors.append(Color(GOLD, wake * (i + u) / last))
	arc.append(trail[-1])
	colors.append(Color(GOLD, wake))
	draw_polyline_colors(arc, colors, 2.0, true)
	for i in range(2, arc.size(), 5):
		light(STAR, arc[i], 13, GOLD, colors[i].a)


func draw_lullaby():
	var tip := moon_position()
	var t := cursor - RELEASE
	var wake := smoothstep(1, 6, cursor) * (1.0 - smoothstep(0, 7, t))
	draw_trail(wake)
	light(GLOW, tip, 66, LILAC, 0.62 * wake)
	var flash := smoothstep(-2, 0, t) * (1.0 - smoothstep(0, 6, t))
	light(STAR, tip, 49, GOLD, flash)
	if t <= 0.0:
		return
	# The spell leaves the crescent here. The actual card transfer is a turn-start effect.
	for i in 24:
		var u := (t - i % 5) / (12.0 + i % 9)
		if u <= 0.0 or u >= 1.0:
			continue
		var angle := i * 2.4
		var p := release_point + Vector2(-0.86 + 0.65 * cos(angle), sin(angle)) * (92 * u)
		p.y += 98 * u * u
		light(STAR, p, 6 + i % 12, LILAC if i % 3 else GOLD, sin(PI * u))


func draw_farewell():
	var glow := smoothstep(20, 34, cursor) * (1.0 - smoothstep(34, 45, cursor))
	light(GLOW, Vector2(19, -74), 185, LILAC, 0.62 * glow)
	for i in 48:
		var u := (cursor - 20 - i % 13) / (10.0 + i % 7)
		if u <= 0.0 or u >= 1.0:
			continue
		var origin := Vector2(16, -160 + i * 7)
		var p := origin + Vector2((38 + 94 * u) * sin(2.4 * i + 2 * u), -135 * u)
		light(STAR, p, 9 + i % 16, LILAC if i % 2 else GOLD, sin(PI * u))
