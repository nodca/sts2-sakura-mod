extends Node2D

const FPS := 24.0
const CONTACTS := {
	"ShadowClaws": [14, 24, 35],
	"ShadowBite": [23],
	"ShadowVeil": [25],
	"ShadowSurge": [26],
}
# The ten relative shape keys share the mesh's original skin weights.
const DRAPE := [18, 23, 26, 29, 32, 34, 36, 39, 42, 45, 49]
const SPAN := Vector2(16.5, 12.75)
const CENTER := Vector2(-1.1, 5.25)
const RESOLUTION := 64
const SCALE := 49.0
const ORIGIN := Vector2(-86, 234)

var fast_cast := false
var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/Shadow.glb").instantiate()
var player: AnimationPlayer = model.get_node("AnimationPlayer")
var cloak: MeshInstance3D = model.get_node("Skeleton3D/Cloak")
var skeleton: Skeleton3D = model.get_node("Skeleton3D")
var cowl := skeleton.find_bone("Cowl")
var eyes: Node2D = preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow_eyes.tscn").instantiate()
var silk := ShaderMaterial.new()
var view := SubViewport.new()
var body := Sprite2D.new()
var clip := ""
var cursor := 0.0
var next_hit := 0
var limit := -1


func _ready():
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


func begin(action: String, _aim := Vector2.ZERO) -> bool:
	if clip == "Death" or (action == "Hit" and limit >= 0) or not player.has_animation(action):
		return false
	clip = action
	eyes.visible = clip == "ShadowBite"
	if eyes.visible:
		var glow: AnimationPlayer = eyes.get_node("Player")
		glow.stop()
		glow.play("play")
	next_hit = 0
	limit = CONTACTS[action][0] - 1 if CONTACTS.has(action) else -1
	player.play(action)
	pose(0.0)
	return true


func contact(index: int) -> bool:
	if index != next_hit or limit < 0:
		return false
	var hits: Array = CONTACTS[clip]
	pose(hits[index])
	next_hit += 1
	limit = hits[next_hit] - 1 if next_hit < hits.size() else -1
	return true


func finish():
	# A kill or a cancelled strike can leave contacts outstanding.
	if limit >= 0:
		begin("Idle")


func _process(delta: float):
	var rate := 1.0
	if limit >= 0:
		# The first attack follows the existing gather/eyes wind-up. Later
		# rakes can resolve only 0.25 s apart against a blocking player.
		if clip == "ShadowClaws":
			rate = 1.6 if next_hit == 0 else 2.0
		elif clip == "ShadowBite":
			rate = 2.75
	var frame := cursor + delta * FPS * rate
	if limit >= 0:
		frame = minf(frame, limit)
	if frame >= player.current_animation_length * FPS:
		if clip == "Death":
			hide()
			set_process(false)
		else:
			begin("Idle")
	elif frame != cursor:
		pose(frame)


func windup_seconds() -> float:
	return (limit + 1 - cursor) / FPS


func cast_contact() -> float:
	return float(eyes.get_meta("contact_time", 0.0)) if clip == "ShadowBite" else -1.0


func launch_origin() -> Variant:
	return null


func owns_travel() -> bool:
	return false


func owns_impact() -> bool:
	return false


func owns_cues() -> bool:
	return false


func cue_resource(_action: String, _contact_index: int) -> String:
	return ""


func persists_after_death() -> bool:
	return false


func style_impact(_effect: Node2D):
	pass
