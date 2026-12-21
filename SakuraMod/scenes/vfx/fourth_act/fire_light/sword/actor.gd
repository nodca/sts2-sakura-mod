extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const CUTS := {"Slash": [17], "DoubleCut": [14, 26]}
const SCALE := 46.0
const EDGE := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/edge.gdshader")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/Sword.glb").instantiate()
var steel := ShaderMaterial.new()
var pearl := ShaderMaterial.new()
var lacquer := ShaderMaterial.new()
var next_hit := 0
var target := Vector2.ZERO
var fall_start := Vector2.ZERO
var shadow := Sprite2D.new()


func _ready():
	for action in CUTS:
		contacts[action] = CUTS[action][0]
	for mat in [steel, pearl, lacquer]:
		mat.shader = EDGE
	steel.set_shader_parameter("blade", true)
	lacquer.set_shader_parameter("polished", true)
	for obj in model.find_children("*", "MeshInstance3D"):
		# The skinned trail can swing well outside its small rest bounds.
		obj.extra_cull_margin = 12.0
		for i in obj.mesh.get_surface_count():
			match obj.mesh.surface_get_material(i).resource_name:
				"Enamel": obj.set_surface_override_material(i, pearl)
				"Crystal", "Contour": obj.set_surface_override_material(i, lacquer)
				"Steel": obj.set_surface_override_material(i, steel)
	mount(model, Vector2i(1152, 864), 12.0, SCALE)
	shadow.texture = preload("res://SakuraMod/images/vfx/fourth_act/common/glow.png")
	shadow.show_behind_parent = true
	shadow.hide()
	add_child(shadow)
	move_child(shadow, 0)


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
	next_hit = 0
	target = to_local(aim) if aim != Vector2.ZERO else Vector2.ZERO
	return true


func contact(index: int) -> bool:
	if index != next_hit or not super.contact(0):
		return false
	next_hit += 1
	if next_hit < CUTS[clip].size():
		limit = CUTS[clip][next_hit] - 1
	return true


func _process(delta: float):
	# The hilt has finished bouncing. Keep the last viewport texture in the room.
	if clip == "Death" and cursor + delta * FPS >= 40.0:
		pose(40.0)
		set_process(false)
		return
	# The native damage delay + pre-hit wait leave 0.25 s for the 12-frame reversal.
	var step := windup_delta(delta)
	if limit >= 0 and next_hit > 0:
		step *= 2.0
	advance(step)


func lunge(frame: float) -> Vector2:
	if target == Vector2.ZERO:
		return Vector2.ZERO
	# Position only the live sprite. The encounter slot, intent and hitbox stay put.
	# Offsets are the blade's contact stars in the GLB's orthographic XY plane.
	if clip == "Slash":
		var reach := smoothstep(10, 17, frame) * (1.0 - smoothstep(21, 34, frame))
		return (target - Vector2(-6.24, 0.53) * SCALE) * reach
	var reach := smoothstep(8, 14, frame) * (1.0 - smoothstep(30, 43, frame))
	var star := Vector2(-6.11, 0.36).lerp(Vector2(-6.32, -0.53), smoothstep(16, 26, frame))
	return (target - star * SCALE) * reach


func pose(frame: float):
	super.pose(frame)
	var heat := 0.0
	var gleam := -1.0
	var spent := 0.0
	body.position = Vector2.ZERO
	if clip == "Charge":
		heat = smoothstep(0, 8, frame) * (1.0 - smoothstep(17, 30, frame))
		gleam = 1.0 - frame / 9.0
	elif clip == "Death":
		spent = smoothstep(3, 15, frame)
		body.position = fall_start * (1.0 - smoothstep(0, 10, frame))
		var tilt := smoothstep(20, 26, frame)
		shadow.visible = frame > 6.0
		shadow.position = body.position + Vector2(-94.0 * tilt, 234.0)
		shadow.scale = Vector2(lerpf(90, 690, tilt), 25) / shadow.texture.get_size()
		shadow.modulate = Color(0.03, 0.02, 0.08, 0.76 * smoothstep(6, 11, frame))
	elif CUTS.has(clip):
		body.position = lunge(frame)
		for hit in CUTS[clip]:
			var age: float = frame - hit
			heat = maxf(heat, smoothstep(-4, -1, age) * (1.0 - smoothstep(1, 4, age)))
			if absf(age) <= 2.0:
				gleam = 0.85 - age * 0.56
	steel.set_shader_parameter("fire", heat)
	steel.set_shader_parameter("gleam", gleam)
	steel.set_shader_parameter("spent", spent)
	pearl.set_shader_parameter("spent", spent)


func cast_contact() -> float:
	return windup_seconds() - 1.0 / FPS if CUTS.has(clip) else -1.0


func persists_after_death() -> bool:
	return true
