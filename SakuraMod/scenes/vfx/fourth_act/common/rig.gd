extends Node2D

# FourthActRigActor releases each held contact from the native damage callback.
const FPS := 24.0

var fast_cast := false
var player: AnimationPlayer
var contacts: Dictionary[String, int] = {}
var view := SubViewport.new()
var body := Sprite2D.new()
var clip := ""
var cursor := 0.0
var limit := -1


func mount(model: Node3D, resolution: Vector2i, height: float, scale_per_unit: float):
	player = model.get_node("AnimationPlayer")
	var standee := get_parent() as Sprite2D
	scale = Vector2.ONE / standee.scale
	view.size = resolution
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	add_child(view)
	view.add_child(model)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = height
	camera.position.z = 20.0
	view.add_child(camera)
	camera.current = true
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	begin("Idle")

	# Keep the native bounds, hit flash and charge material on the live silhouette.
	body.texture = view.get_texture()
	body.scale = Vector2.ONE * height * scale_per_unit / resolution.y
	body.material = standee.material
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("viewport_texel_scale", standee.scale.y / body.scale.y)
	body.show_behind_parent = true
	add_child(body)
	standee.material = null
	standee.self_modulate.a = 0.0


func begin(action: String, _aim := Vector2.ZERO) -> bool:
	if clip == "Death" or (action == "Hit" and limit >= 0) or not player.has_animation(action):
		return false
	clip = action
	cursor = 0.0
	limit = contacts.get(action, 0) - 1
	player.play(clip, 0.0 if clip == "Idle" else 0.09)
	player.seek(0.0)
	pose(0.0)
	return true


func contact(index: int) -> bool:
	if index != 0 or limit < 0:
		return false
	var frame := limit + 1
	limit = -1
	pose(frame)
	player.advance(0.0)
	return true


func finish():
	if limit >= 0:
		begin("Idle")


func windup_seconds() -> float:
	return (limit + 1 - cursor) / FPS


func cast_contact() -> float:
	return -1.0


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


func windup_delta(delta: float) -> float:
	return delta * 2.0 if fast_cast and limit >= 0 else delta


func _process(delta: float):
	advance(windup_delta(delta))


func advance(step: float):
	var frame := cursor + step * FPS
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


func pose(frame: float):
	# Advance manually so a fast-mode release also advances the animation blend.
	player.advance((frame - cursor) / FPS)
	cursor = frame
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
