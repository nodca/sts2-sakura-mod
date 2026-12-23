extends SubViewport

# The camera covers 600 combat pixels. The 18-unit crest occupies 450 of those.
const MODEL := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/Illusion.glb")
const GOLD := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/gold.gdshader")
const HOLD := {"BeguilingStrike": 7, "LuredFall": 7, "Shuffle": 4, "Reweave": 14}
const FPS := 24.0
# Seconds a strike winds up: long enough for its mirror to stand before it breaks.
const WINDUP := {"BeguilingStrike": 0.6, "LuredFall": 0.6}

var model := MODEL.instantiate()
var player: AnimationPlayer = model.get_node("AnimationPlayer")
var bones: Skeleton3D = model.get_node("Illusion/Skeleton3D")
var heart := bones.find_bone("Heart")
var reverse_heart := bones.find_bone("Rear_Heart")
var flare := Sprite2D.new()
var gold := ShaderMaterial.new()
var clip := ""
var frame := 0.0
var stop := -1
var finished := false
# Seconds since the clip began, doubled on Fast Mode. It runs on while the pose is held.
var clock := 0.0
var speed := 1.0
# Where the current strike is aimed, in global coordinates.
var aims := PackedVector2Array()


func _ready():
	size = Vector2i(576, 864)
	transparent_bg = true
	own_world_3d = true
	msaa_3d = Viewport.MSAA_4X
	add_child(model)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 24
	camera.position.z = 30
	add_child(camera)
	gold.shader = GOLD
	bones.get_node("Reliquary").material_override = gold
	flare.texture = preload("res://SakuraMod/images/vfx/fourth_act/common/star.png")
	add_child(flare)
	player.speed_scale = 0


func begin(action: String, at := PackedVector2Array(), fast := false):
	finished = false
	aims = at
	clock = 0.0
	speed = 2.0 if fast else 1.0
	set_process(true)
	clip = action
	stop = HOLD.get(action, -1)
	player.play(action)
	pose(0)


func contact():
	if stop >= 0:
		var strike := stop + 1
		stop = -1
		pose(strike)


func pose(f: float):
	frame = f
	player.seek(frame / FPS, true)
	var progress := frame / (player.current_animation_length * FPS)
	var burst := 0.0
	var haze := 0.0
	if clip == "Idle":
		burst = 0.13 + 0.13 * cos(progress * TAU * 2)
	elif clip == "Death":
		burst = smoothstep(0, 8, frame) * (1.0 - smoothstep(9, 14, frame))
	elif clip == "ProjectionFade":
		haze = 0.42 * smoothstep(0, 10, frame)
	elif HOLD.has(clip):
		burst = maxf(0, 1.0 - absf(frame - HOLD[clip]) / 6.0)
	gold.set_shader_parameter("pulse", burst)
	gold.set_shader_parameter("haze", haze)
	gold.set_shader_parameter("sweep", lerpf(-15, 15, progress))
	# Both faces carry the same relief. Use the jewel facing the camera.
	var a := bones.get_bone_global_pose(heart).origin
	var b := bones.get_bone_global_pose(reverse_heart).origin
	var center := bones.to_global(a.lerp(b, -0.22 if a.z > b.z else 1.22))
	flare.position = get_camera_3d().unproject_position(center)
	flare.scale = Vector2.ONE * (0.12 + burst * 0.63)
	flare.rotation = frame * 0.09
	flare.modulate.a = burst * smoothstep(0.0, 0.6, absf(a.z - b.z))
	render_target_update_mode = UPDATE_ONCE


func _process(delta: float):
	if finished:
		return
	clock += delta * speed
	var next := frame + delta * FPS
	if stop >= 0:
		if WINDUP.has(clip):
			# Lean back slowly and hold the last moment; the blow itself plays at full rate.
			next = stop * smoothstep(0.0, WINDUP[clip] * 0.85, clock)
		next = minf(next, stop)
	if next >= player.current_animation_length * FPS:
		if clip in ["Death", "ProjectionFade", "Hit"]:
			finished = true
			set_process(false)
		else:
			begin("Idle")
	elif next != frame:
		pose(next)
