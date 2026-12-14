extends Node2D

const Stage := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/stage.gd")
const SCALE := 600.0 / 864.0
var projection := false
var group: StringName
var body := Sprite2D.new()
var shared: Stage
var local: Stage
var standee: Sprite2D
var dying := false


func _ready():
	standee = get_parent()
	body.scale = Vector2.ONE * SCALE / standee.scale
	add_child(body)
	if not projection:
		shared = Stage.new()
		add_child(shared)
		shared.begin("Idle")
		add_to_group(group)
		bind_stage(shared)
	else:
		find_source()


# The left projection may enter the room before the real body. Keep the PNG until bound.
func find_source():
	var source = get_tree().get_first_node_in_group(group)
	if source != null:
		bind_stage(source.shared)


func bind_stage(stage: Stage):
	shared = stage
	body.texture = shared.get_texture()
	standee.self_modulate.a = 0.0
	# Use the same sweep and silhouette on every copy, not independent wind noise.
	standee.material = null


func begin(action: String) -> bool:
	if dying or not is_instance_valid(shared):
		return false
	if action in ["Hit", "ProjectionFade"]:
		if action == "Hit" and shared.stop >= 0:
			return false
		dying = action == "ProjectionFade"
		if not local:
			local = Stage.new()
			add_child(local)
		local.begin(action)
		body.texture = local.get_texture()
	elif not projection:
		end_hit()
		dying = action == "Death"
		shared.begin(action)
	return true


func contact(action: String):
	if is_instance_valid(shared) and shared.clip == action:
		shared.contact()


func end_hit():
	if local:
		local.queue_free()
		local = null
		body.texture = shared.get_texture()
		body.self_modulate = Color.WHITE


func _process(_delta):
	if not is_instance_valid(shared):
		if projection and not dying:
			find_source()
		return
	if projection and shared.clip == "Death" and not dying:
		begin("ProjectionFade")
	if local:
		if local.finished:
			if dying:
				hide()
				set_process(false)
			else:
				end_hit()
		elif dying:
			body.self_modulate.a = 1.0 - smoothstep(0, 12, local.frame)
		else:
			body.self_modulate = Color.WHITE * (1.0 + 0.55 * (1.0 - smoothstep(0, 4, local.frame)))
			body.self_modulate.a = 1
	elif dying:
		body.self_modulate.a = 1.0 - smoothstep(20, 34, shared.frame)
		if shared.finished:
			hide()
			set_process(false)
