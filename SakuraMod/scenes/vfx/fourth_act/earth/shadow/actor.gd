extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

# The ten relative shape keys share the mesh's original skin weights.
const DRAPE := [18, 23, 26, 29, 32, 34, 36, 39, 42, 45, 49]
const SPAN := Vector2(16.5, 12.75)
const CENTER := Vector2(-1.1, 5.25)
const RESOLUTION := 64
const SCALE := 49.0
const ORIGIN := Vector2(-86, 234)

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/Shadow.glb").instantiate()
var cloak: MeshInstance3D = model.get_node("Skeleton3D/Cloak")
var skeleton: Skeleton3D = model.get_node("Skeleton3D")
var cowl := skeleton.find_bone("Cowl")
var eyes: Node2D = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow_eyes.tscn").instantiate()
var silk := ShaderMaterial.new()


func _ready():
	contacts["ShadowClaws"] = [14, 24, 35]
	contacts["ShadowBite"] = [23]
	contacts["ShadowVeil"] = [25]
	contacts["ShadowSurge"] = [26]
	blend = 0.0
	player = model.get_node("AnimationPlayer")
	var standee := get_parent() as Sprite2D
	scale = Vector2.ONE / standee.scale
	view.size = Vector2i(SPAN * RESOLUTION)
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(view)
	view.add_child(model)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = SPAN.y
	camera.position = Vector3(CENTER.x, CENTER.y, 30)
	view.add_child(camera)
	camera.current = true
	silk.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/silk.gdshader")
	silk.set_shader_parameter("ink", preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/ink.png"))
	cloak.material_override = silk
	player.speed_scale = 0.0
	begin("Idle")

	# Keep the original hitbox, intent and feet. Only the rendered sprite changes.
	body.texture = view.get_texture()
	body.scale = Vector2.ONE * SCALE / RESOLUTION
	body.position = ORIGIN + Vector2(CENTER.x, -CENTER.y) * SCALE
	body.material = standee.material
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("viewport_texel_scale", standee.scale.y / body.scale.y)
	add_child(body)
	eyes.scale = Vector2.ONE * 0.55
	add_child(eyes)
	standee.material = null
	standee.self_modulate.a = 0.0


func pose(frame: float):
	cursor = frame
	player.seek(frame / FPS, true)
	if clip == "ShadowBite":
		# Project the hood opening, not the static top of the hitbox.
		var skin := skeleton.get_bone_global_pose(cowl) * skeleton.get_bone_global_rest(cowl).affine_inverse()
		var face := skin * Vector3(-0.43, 8.57, 0.0)
		eyes.position = ORIGIN + Vector2(face.x, -face.y) * SCALE - Vector2(-29, 90) * eyes.scale
	if clip == "Death":
		for i in cloak.get_blend_shape_count():
			var weight := clampf(inverse_lerp(DRAPE[i], DRAPE[i + 1], frame), 0.0, 1.0)
			if i + 2 < DRAPE.size():
				weight -= clampf(inverse_lerp(DRAPE[i + 1], DRAPE[i + 2], frame), 0.0, 1.0)
			cloak.set_blend_shape_value(i, weight)
		silk.set_shader_parameter("drain", smoothstep(11.0, 25.0, frame))
		silk.set_shader_parameter("pooled", clampf((frame - 24.0) / 12.0, 0.0, 1.0))
		body.self_modulate.a = 1.0 - smoothstep(68.0, 86.0, frame)
	view.render_target_update_mode = SubViewport.UPDATE_ONCE


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	eyes.visible = clip == "ShadowBite"
	if eyes.visible:
		var glow: AnimationPlayer = eyes.get_node("Player")
		glow.stop()
		glow.play("play")
	return true


func windup_delta(delta: float) -> float:
	var step := super.windup_delta(delta)
	# The first strike follows the existing gather/eyes wind-up.
	if limit >= 0 and next_hit == 0:
		if clip == "ShadowClaws":
			step *= 1.6
		elif clip == "ShadowBite":
			step *= 2.75
	return step


func cast_contact() -> float:
	return float(eyes.get_meta("contact_time", 0.0)) if clip == "ShadowBite" else -1.0
