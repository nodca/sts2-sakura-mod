extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 56.0
const HEIGHT := 12.0
const RES := Vector2i(1056, 1344)
const BLADES := [9, 15, 21, 27, 33]
const LAUNCH := 8
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/wind/windy.png")
const PIGMENTS := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/pigments.png")
const GLOW := preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")
const STAR := preload("res://SakuraMod/images/vfx/fourth_act/common/star.png")
const JADE := Color("a2ffe0")
const PEARL := Color("fff5bf")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/Windy.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Windy/Skeleton3D")
var right := skeleton.find_bone("Digit.R3")
var left := skeleton.find_bone("Digit.L3")
var gather: Node2D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/gale_gather.tscn").instantiate()
var ball: Sprite2D = gather.get_node("Ball")
var swirl: CPUParticles2D = gather.get_node("Drawn")
var charge: AnimationPlayer = gather.get_node("Player")
var breeze := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var next_hit := 0


func _ready():
	# At 24 fps: gather + flight + the native pre-hit delay. Summon has no flight.
	contacts["WindBlades"] = BLADES[0]
	contacts["Gust"] = 17
	contacts["Summon"] = 11
	contacts["HeavyGale"] = 25
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/ink.gdshader")
	breeze.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/breeze.gdshader")
	breeze.set_shader_parameter("portrait", PORTRAIT)
	breeze.set_shader_parameter("pigments", PIGMENTS)
	breeze.next_pass = ink
	skeleton.get_node("Sylph").material_override = breeze
	charge.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	add_child(gather)
	mount(model, RES, HEIGHT, SCALE)
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("soften_ink", true)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	next_hit = 0
	gather.visible = clip == "Gust" or clip == "WindBlades"
	if gather.visible:
		charge.play("play")
		charge.seek(0.0, true)
		swirl.speed_scale = 2.0 if fast_cast else 1.0
		swirl.restart()
	return true


func palm(hand: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(hand).origin
	return Vector2(p.x, -p.y) * SCALE


func bolt_origin() -> Vector2:
	# Instant mode can request the projectile before the first process tick.
	if clip == "Gust" and cursor < LAUNCH:
		pose(LAUNCH)
	return to_global(palm(right))


func contact(index: int) -> bool:
	if clip != "WindBlades":
		return super.contact(index)
	# Only unlock the next stroke when BeforeDamage actually fires.
	if index != next_hit or not super.contact(0):
		return false
	next_hit += 1
	if next_hit < BLADES.size():
		limit = BLADES[next_hit] - 1
	return true


func pose(frame: float):
	var previous := cursor
	super.pose(frame)
	if clip == "Gust" or clip == "WindBlades":
		# A single tick can skip the entire blend in instant mode. Settle the
		# skeleton before reading the launch point, not on the following tick.
		if previous < LAUNCH and frame >= LAUNCH:
			player.advance(0.0)
		# Reuse GaleGather's authored offsets, keeping its core on the moving hand.
		gather.position = palm(right) - ball.position
		charge.seek(frame / FPS, true)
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
			var last: int = BLADES[-1] if clip == "WindBlades" else int(contacts[clip])
			glow = smoothstep(0, 8, frame) * (1.0 - smoothstep(last, last + 9, frame))
			if clip == "Summon":
				blink = smoothstep(2, 5, frame) * (1.0 - smoothstep(13, 18, frame))
	breeze.set_shader_parameter("light_up", glow)
	breeze.set_shader_parameter("blink", blink)
	queue_redraw()


func light(tex: Texture2D, p: Vector2, radius: float, tint: Color, alpha: float):
	if alpha > 0.0:
		var size := Vector2.ONE * radius
		draw_texture_rect(tex, Rect2(p - size, 2.0 * size), false, Color(tint, alpha))


func flare(hand: int, frame: int):
	var age := cursor - frame
	var pulse := smoothstep(-4, 0, age) * (1.0 - smoothstep(0, 5, age))
	if pulse <= 0.0:
		return
	var p := palm(hand)
	light(GLOW, p, 64, JADE, 0.73 * pulse)
	light(STAR, p, 34, PEARL, pulse)


func _draw():
	match clip:
		"Gust":
			flare(right, LAUNCH)
		"WindBlades":
			for strike in BLADES:
				flare(right, strike)
		"Summon", "HeavyGale":
			var frame := 11 if clip == "Summon" else 12
			flare(right, frame)
			flare(left, frame)
		"Death":
			if cursor >= 14.0:
				disperse()


func disperse():
	# Let the unravelled silk rise as two counter-rotating flights of feathers.
	for i in 72:
		var start := 16.0 + (i % 22)
		var age := (cursor - start) / (11.0 + i % 6)
		if age <= 0.0 or age >= 1.0:
			continue
		var a := 2.4 * i + (1.0 if i % 2 else -1.0) * age * 2.8
		var y := lerpf(238, -223, smoothstep(17, 37, start))
		var radius := (42.0 + i % 9 * 10) * (0.7 + age)
		var p := Vector2(radius * cos(a), y + 39 * sin(a) - 123 * age)
		var alpha := sin(age * PI)
		var tint := PEARL if i % 3 else JADE
		light(GLOW, p, 35, tint, 0.48 * alpha)
		if i % 3 == 1:
			light(STAR, p, 12 + i % 14, tint, alpha)
		else:
			var axis := Vector2.from_angle(a + age * 3.0) * (10 + i % 13) * alpha
			var bend := axis.orthogonal()
			draw_colored_polygon(
				[p - axis, p - bend * 0.32, p + axis, p + bend * 0.06], Color(tint, alpha)
			)


func cast_contact() -> float:
	return float(gather.get_meta("contact_time", 0.0)) if clip in ["WindBlades", "Gust"] else -1.0


func launch_origin() -> Variant:
	return bolt_origin() if clip == "Gust" else null
