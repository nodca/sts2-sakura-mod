extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 56.0
# Only the detached drops and ribbons are sprites. Metadata follows the Blender material keys.
const SPRAY: SpriteFrames = preload("spray.res")
var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var drops := Sprite2D.new()
var curves: PackedVector3Array


func _ready():
	contacts["Downpour"] = [19]
	contacts["CloudCover"] = [17]
	contacts["Flood"] = [24]
	var model := preload("Rain.glb").instantiate()
	surface.shader = preload("rain.gdshader")
	surface.set_shader_parameter("portrait", preload("pigment.png"))
	surface.set_shader_parameter("ramps", preload("ramps.png"))
	surface.set_shader_parameter("lashes", preload("lashes.png"))
	ink.shader = preload("ink.gdshader")
	surface.next_pass = ink
	model.get_node("Rain/Skeleton3D/Nimbus").material_override = surface
	mount(model, Vector2i(1088, 1360), 12.0, SCALE)
	drops.scale = Vector2.ONE * (12.0 * SCALE / 840.0)
	add_child(drops)


func windup_delta(delta: float) -> float:
	var step := super.windup_delta(delta)
	# The shared FloodRise launches the ground wave after 0.45 s. Reach the
	# push on frame 15 then play normally while FloodWave travels to the target.
	if clip == "Flood" and cursor < 15.0:
		step *= 15.0 / (0.45 * FPS)
	return step


func pose(frame: float):
	super.pose(frame)
	# Counter the low dip on Flood without pushing the idle wings into the top HUD.
	body.position.y = -62.0
	if clip == "Flood":
		body.position.y -= 20.0 * (smoothstep(20.0, 26.0, frame) - smoothstep(30.0, 37.0, frame))
	drops.position = body.position
	if frame == 0.0:
		curves = SPRAY.get_meta(clip)
	var last := curves.size() - 1
	var i := mini(floori(frame), last)
	var state := curves[i].lerp(curves[mini(i + 1, last)], frame - i)
	surface.set_shader_parameter("blink", curves[i].x)
	surface.set_shader_parameter("pearl", state.y)
	surface.set_shader_parameter("release", state.z)
	ink.set_shader_parameter("release", state.z)
	drops.texture = SPRAY.get_frame_texture(clip, mini(roundi(frame), last))
