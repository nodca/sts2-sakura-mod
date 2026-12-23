extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 56.0
const DRAGON_CONTACT := 24
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/water/watery.png")
const PIGMENTS := preload("pigments.png")
# Only the external foam is baked. Each clip also carries Blender's material curves.
const SPRAY: SpriteFrames = preload("spray.res")

var model: Node3D = preload("Watery.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Watery/Skeleton3D")
var palm := skeleton.find_bone("Spring.L")
var finger := skeleton.find_bone("Long.L.03")
var current := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var foam := Sprite2D.new()
var launch := 0
var curves: PackedVector4Array


func _ready():
	contacts["TidalDraw"] = [11]
	contacts["WaterDragon"] = [DRAGON_CONTACT]
	contacts["DragonEcho"] = [13]
	contacts["Flood"] = [12]
	current.shader = preload("current.gdshader")
	ink.shader = preload("ink.gdshader")
	current.set_shader_parameter("portrait", PORTRAIT)
	current.set_shader_parameter("pigments", PIGMENTS)
	current.next_pass = ink
	skeleton.get_node("Undine").material_override = current
	mount(model, Vector2i(1088, 1360), 12.0, SCALE)
	foam.scale = Vector2.ONE * (12.0 * SCALE / 840.0)
	add_child(foam)


func _process(delta: float):
	var step := windup_delta(delta)
	if clip == "DragonEcho" and limit < 0 and cursor + step * FPS >= player.current_animation_length * FPS:
		# The optional second stroke ends exactly where the main cast starts to recover.
		var overflow := cursor + step * FPS - player.current_animation_length * FPS
		begin("WaterDragon")
		limit = -1
		pose(DRAGON_CONTACT)
		advance(overflow / FPS)
	else:
		advance(step)


func bolt_origin() -> Vector2:
	if cursor < launch:
		pose(launch)
	player.advance(0.0)
	var echo := clip == "DragonEcho"
	var p := skeleton.get_bone_global_pose(palm if echo else finger).origin
	var core := Vector2(-12, 23) if echo else Vector2(-27, -70)
	return to_global((Vector2(p.x, -p.y) + core / 200.0) * SCALE)


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		curves = SPRAY.get_meta(clip)
		# One native pre-hit frame, plus twelve travel frames for the dragon.
		launch = 11 if clip == "WaterDragon" else (0 if clip == "DragonEcho" else limit)
	var last := curves.size() - 1
	var index := mini(floori(frame), last)
	var state := curves[index].lerp(curves[mini(index + 1, last)], frame - index)
	current.set_shader_parameter("blink", state.x)
	current.set_shader_parameter("surge", state.y)
	current.set_shader_parameter("tide", state.z)
	current.set_shader_parameter("glint", state.w)
	current.set_shader_parameter("flow", frame / last + (0.5 if clip == "DragonEcho" else 0.0))
	ink.set_shader_parameter("tide", state.z)
	foam.texture = SPRAY.get_frame_texture(clip, mini(roundi(frame), last))


func cast_contact() -> float:
	return float(launch) / FPS if clip in ["TidalDraw", "WaterDragon", "Flood"] else -1.0


func launch_origin() -> Variant:
	return bolt_origin() if clip in ["WaterDragon", "DragonEcho"] else null
