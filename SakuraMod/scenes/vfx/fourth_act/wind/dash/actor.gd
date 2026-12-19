extends "res://SakuraMod/scenes/vfx/fourth_act/wind/attendant.gd"

const RELEASE := 7
const HEIGHT := 7.6
const SCALE := 63.72
const RES := Vector2i(1120, 760)
const MINT := Color("a5ffeb")
const GLOW := preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/Dash.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Dash/Skeleton3D")
var head := skeleton.find_bone("Head")
var jewel := skeleton.get_bone_global_rest(head).affine_inverse() * Vector3(-1.94, -1.195, 1.34)
var echoes: Array[Sprite2D] = []
var fur := ShaderMaterial.new()


func _ready():
	contacts["Pounce"] = RELEASE
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/ink.gdshader")
	fur.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/fur.gdshader")
	fur.next_pass = ink
	skeleton.get_node("Vixen").material_override = fur
	mount(model, RES, HEIGHT, SCALE)
	# Share the live texture; no extra render or texture readback for the wake.
	var additive := CanvasItemMaterial.new()
	additive.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	for i in 2:
		var echo := Sprite2D.new()
		echo.texture = body.texture
		echo.material = additive
		echo.scale = body.scale
		echo.show_behind_parent = true
		echo.visible = false
		add_child(echo)
		move_child(echo, 0)
		echoes.append(echo)


func pose(frame: float):
	super.pose(frame)
	var flare := 0.0
	var wake := 0.0
	body.position = Vector2.ZERO
	if clip == "Pounce":
		# Compress, launch at the slash, then brake on the forepaws and bound back.
		var launch := smoothstep(3.0, 8.0, frame)
		var back := smoothstep(14.0, 22.0, frame)
		body.position.x = -204.0 * (launch - back)
		body.position.y = -31.0 * sin(PI * launch) - 48.0 * sin(PI * back)
		flare = smoothstep(0, 4, frame) * (1.0 - smoothstep(RELEASE, 11, frame))
		wake = smoothstep(4, RELEASE, frame) * (1.0 - smoothstep(8, 12, frame))
	elif clip == "Death":
		var scatter := smoothstep(15, 33, frame)
		fur.set_shader_parameter("scatter", scatter)
		fur.next_pass.set_shader_parameter("scatter", scatter)
	fur.set_shader_parameter("charge", 0.58 * flare)
	for i in echoes.size():
		var echo := echoes[i]
		echo.visible = wake > 0.0
		echo.position = body.position + Vector2(53, -3) * (i + 1)
		echo.modulate = Color(MINT, wake * (0.24 - 0.14 * i))
	queue_redraw()


func _draw():
	if clip == "Pounce":
		var glow := smoothstep(0, 3, cursor) * (1.0 - smoothstep(5, 8, cursor))
		if glow > 0.0:
			var mark := skeleton.get_bone_global_pose(head) * jewel
			var forehead := body.position + Vector2(mark.x, -mark.y) * SCALE
			draw_texture_rect(GLOW, Rect2(forehead - Vector2.ONE * 39, Vector2.ONE * 78), false, Color(MINT, glow))
	elif clip == "Death" and cursor >= 15.0:
		# The flecks lift from the same left-to-right edge as the dissolving fur.
		for i in 48:
			var origin := Vector2(-168 + 8 * i, 121 + 37 * sin(i * 2.4))
			var start := 15.0 + 18.0 * inverse_smoothstep((origin.x / SCALE + 4.1) / 8.8)
			var t := (cursor - start) / (5.0 + i % 4)
			if t <= 0.0 or t >= 1.0:
				continue
			var p := origin + Vector2(88 * t * t, -(60 + i % 5 * 12) * t)
			var alpha := sin(t * PI)
			draw_line(p, p + Vector2(9, -6) * alpha, Color(MINT, alpha), 2.5, true)
			draw_texture_rect(GLOW, Rect2(p - Vector2.ONE * 13, Vector2.ONE * 26), false, Color(MINT, alpha * 0.6))


func inverse_smoothstep(t: float) -> float:
	return 0.5 - sin(asin(1.0 - 2.0 * t) / 3.0)
