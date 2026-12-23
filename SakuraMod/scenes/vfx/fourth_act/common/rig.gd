extends Node2D

# FourthActRigActor releases each held contact from the native damage callback.
const FPS := 24.0
# The shortest time between two native hits, standard and Fast: the wait that ends
# CreatureCmd.Damage (0.2 / 0.1 s), then FourthActMoveFx's WithWaitBeforeHit (0.05 / 0.02 s).
const HIT_GAP := 0.25
const HIT_GAP_FAST := 0.12

var fast_cast := false
var player: AnimationPlayer
# Every frame on which a clip's hits land, in order.
var contacts: Dictionary[String, Array] = {}
# Seconds of cross-fade into a clip. Rigs that seek instead of advancing need 0.
var blend := 0.09
var view := SubViewport.new()
var body := Sprite2D.new()
var clip := ""
var cursor := 0.0
var next_hit := 0
# Hold here, one frame before the next contact, until its damage resolves.
var limit := -1
var gap := 0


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
	next_hit = 0
	limit = contacts[action][0] - 1 if contacts.has(action) else -1
	player.play(clip, 0.0 if clip == "Idle" else blend)
	player.seek(0.0)
	pose(0.0)
	return true


func contact(index: int) -> bool:
	if index != next_hit or limit < 0:
		return false
	var hits := contacts[clip]
	var frame := limit + 1
	next_hit += 1
	if next_hit < hits.size():
		await_hit(hits[next_hit], hits[next_hit] - frame)
	else:
		limit = -1
	pose(frame)
	player.advance(0.0)
	return true


func await_hit(frame: int, frames_away: int):
	limit = frame - 1
	gap = frames_away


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
	if limit < 0:
		return delta
	if next_hit == 0:
		return delta * (2.0 if fast_cast else 1.0)
	return delta * maxf(1.0, gap / FPS / (HIT_GAP_FAST if fast_cast else HIT_GAP))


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
