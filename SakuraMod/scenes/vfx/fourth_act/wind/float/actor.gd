extends "res://SakuraMod/scenes/vfx/fourth_act/wind/attendant.gd"

const RELEASE := 10
const HEIGHT := 11.5
const SCALE := 56.0
const RES := Vector2i(480, 920)
const MINT := Color("a5ffeb")
const PEARL := Color("fff5cf")
const GLOW := preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/Float.glb").instantiate()
var silk := ShaderMaterial.new()


func _ready():
	contacts["Updraft"] = RELEASE
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/ink.gdshader")
	silk.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/silk.gdshader")
	silk.next_pass = ink
	model.get_node("Float/Skeleton3D/Gondola").material_override = silk
	mount(model, RES, HEIGHT, SCALE)


func pose(frame: float):
	super.pose(frame)
	var energy := 0.0
	var burst := 0.0
	if clip == "Updraft":
		energy = smoothstep(1, 8, frame) * (1.0 - smoothstep(RELEASE, 18, frame))
	elif clip == "Death":
		burst = smoothstep(6, 11, frame) * (1.0 - smoothstep(12, 16, frame))
		body.self_modulate.a = 1.0 - smoothstep(16, 24, frame)
	silk.set_shader_parameter("radiance", energy)
	silk.set_shader_parameter("burst", burst)
	queue_redraw()


func sparkle(p: Vector2, r: float, tint: Color):
	var points := PackedVector2Array()
	for i in 8:
		var v := Vector2.from_angle(i * PI / 4.0)
		points.append(p + v * Vector2(0.72, 1.0) * r * (1.0 if i % 2 == 0 else 0.28))
	draw_colored_polygon(points, tint)


func _draw():
	if clip == "Updraft":
		# Two streams spiral up from the wings to the move's Center travel anchor.
		var strength := smoothstep(0, 4, cursor) * (1.0 - smoothstep(RELEASE, 15, cursor))
		if strength <= 0.0:
			return
		for side in [-1, 1]:
			var trail := PackedVector2Array()
			var colors := PackedColorArray()
			for j in 32:
				var u := (cursor - (31 - j) * 0.13) / RELEASE
				if u < 0.0 or u > 1.0:
					continue
				trail.append(Vector2(side * 95 * cos(u * TAU), 150) * (1.0 - u))
				colors.append(Color(MINT, strength * j / 31.0))
			if trail.size() > 1:
				draw_polyline_colors(trail, colors, 4.0 * strength, true)
				sparkle(trail[-1], 12.0 * strength, PEARL)
		var r := 69.0 * smoothstep(5, RELEASE, cursor)
		draw_texture_rect(GLOW, Rect2(-Vector2.ONE * r, Vector2.ONE * r * 2), false, Color(MINT, strength))
	elif clip == "Death" and cursor >= 8:
		var origin := Vector2(-5, -145)
		var flash := smoothstep(8, 11, cursor) * (1.0 - smoothstep(11, 17, cursor))
		draw_texture_rect(GLOW, Rect2(origin - Vector2.ONE * 185, Vector2.ONE * 370), false, Color(PEARL, flash))
		for j in 46:
			# The canopy pops first; the falling gondola scatters a smaller shower.
			var canopy := j < 32
			var start := 10 if canopy else 18
			var duration := 16.0 if canopy else 8.0
			var t := clampf((cursor - start - j % 4) / (duration + j % 8), 0, 1)
			if t <= 0.0 or t >= 1.0:
				continue
			var dir := Vector2.from_angle(j * 2.4)
			var p := origin if canopy else Vector2(-37, 166)
			var radius := (65 + (j * 41) % 116) if canopy else (18 + (j * 29) % 73)
			p += dir * radius * (1.0 - pow(1.0 - t, 3.0))
			p.y += (125.0 if canopy else 51.0) * t * t
			sparkle(p, (6 + j % 10) * sin(PI * pow(t, 0.62)), MINT if j % 2 else PEARL)
