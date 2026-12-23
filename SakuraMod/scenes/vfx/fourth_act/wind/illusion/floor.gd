extends Node2D
# The mirror Illusion lays under a target's feet. Whole, its wedges spiral in and lock while the
# move winds up; broken, it gives way on its first frame, drags the air down and closes.
# The origin is on the floor between the feet.

const GLASS := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/glass.gdshader")
const PIT := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/pit.gdshader")
const SILK := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/silk.gdshader")
const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const RADIUS := 250.0
const TILT := 0.27
const WEDGES := 12
const LOCKS := 0.50
const LIGHT: Dictionary[StringName, Color] = {&"violet": Color(1.0, 0.95, 0.82), &"plum": Color(1.0, 0.80, 0.40)}

@export var broken := false
var speed := 1.0
var age := 0.0
var glass := ShaderMaterial.new()
var pit := Polygon2D.new()
var pane := Node2D.new()
var behind := Brush.new()
var front := Brush.new()
var light := Brush.new()


func _ready():
	glass.shader = GLASS
	glass.set_shader_parameter("lying", true)
	glass.set_shader_parameter("falling", broken)
	glass.set_shader_parameter("extent", Vector2(RADIUS, TILT))
	var mouth := PackedVector2Array()
	for i in 48:
		mouth.append(Vector2.from_angle(i * TAU / 48))
	pit.polygon = mouth
	pit.material = ShaderMaterial.new()
	pit.material.shader = PIT
	pit.visible = broken
	pane.material = glass
	pane.draw.connect(draw_pane)
	for brush in [behind, front]:
		brush.ink = SILK
	light.ink = SILK
	light.tint = LIGHT
	# The screen is copied once a frame unless asked: take it with the target already drawn.
	var copy := BackBufferCopy.new()
	copy.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	for layer in [copy, pit, pane, behind, light, front]:
		add_child(layer)
	paint()


func _process(delta: float):
	age += delta * speed
	paint()


func paint():
	glass.set_shader_parameter("turn", 0.0 if broken else -0.8 * pow(1.0 - clampf(age / LOCKS, 0.0, 1.0), 2.0))
	glass.set_shader_parameter("flash", clampf(1.0 - age / 0.08, 0.0, 1.0) * 0.8 if broken else clampf(1.0 - absf(age - LOCKS) / 0.05, 0.0, 1.0) * 0.5)
	pane.queue_redraw()
	behind.wipe(age)
	front.wipe(age)
	light.wipe(age)
	if broken:
		var shut := 1.0 - smoothstep(0.52, 0.74, age)
		pit.scale = Vector2(RADIUS, RADIUS * TILT) * 0.97 * shut
		pit.visible = shut > 0.01
		pit.material.set_shader_parameter("sink", age * 5.0)
		drag_down()
	else:
		gather()
	behind.done()
	front.done()
	light.done()


func on_floor(point: Vector2) -> Vector2:
	return Vector2(point.x, point.y * TILT)


func draw_pane():
	for i in WEDGES * 2:
		var rim := i % 2 == 1
		var a := (i / 2) * TAU / WEDGES
		var b := a + TAU / WEDGES
		var flat := PackedVector2Array()
		if rim:
			for k in 5:
				flat.append(Vector2.from_angle(lerpf(a, b, k / 4.0)) * RADIUS * 1.01)
			flat.append(Vector2.from_angle(b) * RADIUS * 0.5)
			flat.append(Vector2.from_angle(a) * RADIUS * 0.5)
		else:
			flat = PackedVector2Array([Vector2.ZERO, Vector2.from_angle(a) * RADIUS * 0.5, Vector2.from_angle(b) * RADIUS * 0.5])
		var out := Vector2.from_angle((a + b) * 0.5)
		var placed := PackedVector2Array()
		var tint := Color.WHITE
		if broken:
			# The middle goes first; every piece tips inward and drops out of sight.
			var t := maxf(0.0, age - 0.03 - (0.07 if rim else 0.0) - 0.02 * absf(sin(i * 2.1)))
			var fall := 1500.0 * t * t
			var size := 1.0 - smoothstep(0.0, 0.30, t)
			if size <= 0.02:
				continue
			var centre := out * RADIUS * (0.75 if rim else 0.33)
			for point in flat:
				var moved := centre * (1.0 - 0.6 * t) + (point - centre).rotated(sin(i * 3.3) * 2.4 * t) * size
				placed.append(on_floor(moved) + Vector2(0, minf(fall, RADIUS * TILT * 0.8)))
			tint = Color.WHITE.lerp(Color(0.25, 0.14, 0.45), smoothstep(0.02, 0.2, t))
		else:
			var late := 0.016 * (i / 2) + (0.0 if rim else 0.10)
			var t := clampf((age - late) / (LOCKS - 0.22), 0.0, 1.0)
			if t <= 0.0:
				continue
			var in_place := 1.0 - pow(1.0 - t, 3.0)
			var shift := out * RADIUS * 0.75 * (1.0 - in_place)
			for point in flat:
				placed.append(on_floor((point * lerpf(0.35, 1.0, in_place) + shift).rotated(1.5 * (1.0 - in_place))) + Vector2(0, -46 * (1.0 - in_place)))
		pane.draw_polygon(placed, [tint], flat)


# Gauze runs round the mouth and in, faster as the wedges close.
func gather():
	var t := age / LOCKS
	for i in 4:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 25:
			var turn := k / 24.0
			var angle := i * TAU / 4.0 + turn * 3.6
			path.append(on_floor(Vector2.from_angle(angle) * lerpf(RADIUS * 1.55, RADIUS * 0.9, turn)) + Vector2(0, -34 * sin(turn * PI)))
			depth.append(sin(angle))
		for layer in [behind, front]:
			layer.stroke(path, t * 1.5 - 0.6, t * 1.35, 9.0, 1.0, 0.6, 0.6, 0.0, 1.0, depth, 1.0 if layer == front else -1.0)


func drag_down():
	# Falling: gauze is sucked down out of the air, round the target and into the mouth.
	for i in 5:
		var t := (age - 0.02 * i) / 0.42
		if t <= 0.0 or t >= 1.3:
			continue
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 33:
			var s := k / 32.0
			var angle := i * TAU / 5.0 + 0.6 + s * 4.6
			var reach := RADIUS * lerpf(1.12, 0.12, s * s)
			path.append(on_floor(Vector2.from_angle(angle) * reach) + Vector2(0, -470.0 * pow(1.0 - s, 1.5) + 14.0 * s))
			depth.append(sin(angle))
		for layer in [behind, front]:
			layer.stroke(path, pow(clampf(t * 1.05 - 0.22, 0.0, 1.0), 1.3), clampf(t * 1.9, 0.0, 1.0), 17.0, 1.0, 0.55, 0.6, 0.0, 1.0,
				depth, 1.0 if layer == front else -1.0)
	# The blow runs out along the floor.
	var ring := age / 0.24
	if ring < 1.0:
		var wide := RADIUS * (1.0 + 0.75 * (1.0 - pow(1.0 - ring, 2.0)))
		for i in 6:
			var arc := PackedVector2Array()
			for k in 25:
				arc.append(on_floor(Vector2.from_angle((i + k / 24.0 * 0.86) * TAU / 6.0) * wide))
			light.stroke(arc, 0.0, 1.0, 9.0 * (1.0 - ring), 1.0, 0.5, 0.2)
	# Splinters jump off the lip and drop back in.
	for i in 14:
		var life := (age - 0.015 * (i % 4)) / (0.46 + 0.03 * (i % 5))
		if life <= 0.0 or life >= 1.0:
			continue
		var angle := i * TAU / 14.0 + 0.2 * sin(i * 3.0)
		var from := on_floor(Vector2.from_angle(angle) * RADIUS)
		var high := 150.0 + 130.0 * absf(sin(i * 2.4))
		var path := PackedVector2Array()
		for k in 25:
			var s := k / 24.0
			path.append(from * lerpf(1.0, 1.25 - 0.7 * s, s) + Vector2(0, -4.0 * high * s * (1.0 - s)))
		light.stroke(path, life - 0.08, life + 0.08, 8.0, 1.0, 0.45, 0.05)
