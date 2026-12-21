extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 50.0
const BREATH_START := 16
const BREATH_END := 24
const GLOW := preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")
const FLAME := preload("res://SakuraMod/images/vfx/fourth_act/common/flame.png")
const AMBER := Color("ff7923")
const GOLD := Color("ffdb64")

var model: Node3D = preload("Firey.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Firey/Skeleton3D")
var wing := skeleton.find_bone("Sickle.R")
var feather := skeleton.find_bone("Primary.11.R")
var jewel := skeleton.find_bone("Sunstone")
var mouth := skeleton.find_bone("Chant")
var solar := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var launch := 0
var gather: Node2D
var next_hit := 0
var target := Vector2.ZERO
var jet_start := Vector2.ZERO
var stream := ColorRect.new()
var fire := ShaderMaterial.new()


func _ready():
	contacts["Arson"] = 23
	contacts["FlameBreath"] = BREATH_START
	contacts["BreathKindle"] = 7
	contacts["Fireball"] = 25
	ink.shader = preload("ink.gdshader")
	solar.shader = preload("solar.gdshader")
	solar.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/firey/firey.png"))
	solar.set_shader_parameter("pigments", preload("pigments.png"))
	solar.next_pass = ink
	for part in skeleton.get_children():
		if part is MeshInstance3D:
			part.material_override = solar
			part.extra_cull_margin = 8.0
	fire.shader = preload("breath.gdshader")
	stream.material = fire
	stream.mouse_filter = Control.MOUSE_FILTER_IGNORE
	stream.pivot_offset = Vector2(0, 128)
	add_child(stream)
	# Fit the spread wings as well as the narrow resting pose in the same camera.
	mount(model, Vector2i(1456, 1008), 11.52, SCALE)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	var previous := clip
	if not super.begin(action, aim):
		return false
	if gather:
		gather.queue_free()
		gather = null
	next_hit = 0
	if clip == "FlameBreath":
		target = to_local(aim)
	elif clip != "BreathKindle" or previous != "FlameBreath":
		target = Vector2.ZERO
	if clip == "Arson" or clip == "Fireball":
		launch = 9 if clip == "Arson" else 14
		var fx := preload("../fire_core.tscn") if clip == "Arson" else preload("../fireball_charge.tscn")
		gather = fx.instantiate()
		gather.get_node("Player").speed_scale = 2.0 if fast_cast else 1.0
		gather.get_node("Gather").speed_scale = 2.0 if fast_cast else 1.0
		add_child(gather)
		place_gather()
	return true


func joint(bone: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(bone).origin
	return Vector2(p.x, -p.y) * SCALE


func origin() -> Vector2:
	if clip == "Arson":
		return joint(wing).lerp(joint(feather), 0.4)
	# The fireball leaves the circlet, rises between the wings, then pitches forward.
	var start := joint(jewel) + Vector2(0, -0.12) * SCALE
	var p := start.lerp(Vector2(-1.90, -4.01) * SCALE, smoothstep(3, 10, cursor))
	return p + Vector2(-0.98 * smoothstep(10, 14, cursor), 0.34 * smoothstep(11, 14, cursor) - 0.077 * sin(0.74 * cursor)) * SCALE


func place_gather():
	var core := gather.get_node("Core" if clip == "Arson" else "Ball") as Sprite2D
	gather.position = origin() - core.position


func bolt_origin() -> Vector2:
	# In Instant the command can reach launch before the first process tick.
	if cursor < launch:
		pose(launch)
		player.advance(0.0)
	if gather:
		gather.queue_free()
		gather = null
	return to_global(origin())


func contact(index: int) -> bool:
	if clip != "FlameBreath":
		return super.contact(index)
	if index != next_hit or not super.contact(0):
		return false
	# The first strike lands on 16. Every additional strike releases the same
	# eight-frame loop, regardless of how many Burns the battle has accumulated.
	next_hit += 1
	limit = BREATH_END - 1
	return true


func finish():
	if clip == "FlameBreath" and next_hit > 0:
		limit = -1
	else:
		super.finish()


func _process(delta: float):
	var step := windup_delta(delta)
	if clip == "FlameBreath" and limit >= 0 and next_hit > 0 and cursor + step * FPS >= BREATH_END:
		cursor = BREATH_START
		player.seek(cursor / FPS, true)
	advance(step)


func pose(frame: float):
	super.pose(frame)
	if gather:
		place_gather()
	var heat := 0.0
	var blink := 0.0
	match clip:
		"Idle":
			blink = smoothstep(51, 54, frame) * (1.0 - smoothstep(55, 58, frame))
		"Hit":
			blink = smoothstep(0, 3, frame) * (1.0 - smoothstep(5, 10, frame))
		"Arson":
			heat = smoothstep(1, 9, frame) * (1.0 - smoothstep(12, 24, frame))
		"Fireball":
			blink = smoothstep(2, 5, frame) * (1.0 - smoothstep(7, 10, frame))
			heat = smoothstep(1, 12, frame) * (1.0 - smoothstep(15, 31, frame))
		"FlameBreath":
			jet_start = joint(mouth)
			heat = smoothstep(1, 12, frame) * (1.0 - smoothstep(24, 36, frame))
		"BreathKindle":
			blink = smoothstep(0, 4, frame) * (1.0 - smoothstep(15, 20, frame))
			heat = 1.0 - smoothstep(13, 31, frame)
		"Death":
			blink = smoothstep(2, 6, frame)
			var fade := smoothstep(16, 43, frame)
			solar.set_shader_parameter("release", fade)
			ink.set_shader_parameter("release", fade)
	var jet_frame := frame + BREATH_END if clip == "BreathKindle" else frame
	stream.visible = clip in ["FlameBreath", "BreathKindle"] and target != Vector2.ZERO and jet_frame > 8.3 and jet_frame < 32
	if stream.visible:
		var direction := target - jet_start
		stream.position = jet_start - stream.pivot_offset
		stream.rotation = direction.angle()
		stream.size = Vector2(direction.length() + 96, 256)
		fire.set_shader_parameter("reach", direction.length())
		fire.set_shader_parameter("frame", jet_frame)
	solar.set_shader_parameter("heat", heat)
	solar.set_shader_parameter("blink", blink)
	solar.set_shader_parameter("phase", frame * TAU * 5.0 / 96.0)
	queue_redraw()


func light(tex: Texture2D, p: Vector2, radius: float, tint: Color, alpha: float):
	var size := Vector2.ONE * radius
	draw_texture_rect(tex, Rect2(p - size, 2.0 * size), false, Color(tint, alpha))


func _draw():
	if clip == "FlameBreath":
		var glow := smoothstep(2, 8, cursor) * (1.0 - smoothstep(12, 17, cursor))
		light(GLOW, jet_start, 43, AMBER, glow)
	elif clip == "Death" and cursor >= 16:
		for i in 64:
			var birth := 16.0 + i % 22
			var age := (cursor - birth) / (11.0 + i % 6)
			if age <= 0.0 or age >= 1.0:
				continue
			var x := (36 + i % 10 * 8) * sin(i * 2.4 + age * 1.8)
			var y := lerpf(226, -195, smoothstep(16, 38, birth)) - 145 * age
			var opacity := sin(age * PI)
			light(GLOW, Vector2(x, y), 24, AMBER, 0.65 * opacity)
			light(FLAME, Vector2(x, y), 6 + i % 9, GOLD, opacity)


func cast_contact() -> float:
	if clip in ["Arson", "Fireball"]:
		return float(launch) / FPS
	return windup_seconds() - 1.0 / FPS if clip == "FlameBreath" else -1.0


func launch_origin() -> Variant:
	return bolt_origin() if clip in ["Arson", "Fireball"] else null


func owns_travel() -> bool:
	return clip == "FlameBreath"
