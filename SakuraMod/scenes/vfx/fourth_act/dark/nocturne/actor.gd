extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const CURVES := preload("curves.json")

var model: Node3D = preload("Dark.glb").instantiate()
var effects: Node3D = preload("Syzygy.glb").instantiate()
var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var keys: Array
var layer: MeshInstance3D
var shape := -1


func _ready():
	contacts["Envelop"] = 21
	contacts["Nightfall"] = 17
	contacts["VeilReform"] = 27
	contacts["EternalNight"] = 38
	surface.shader = preload("nocturne.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/dark/dark.png"))
	surface.set_shader_parameter("open_arms", preload("res://SakuraMod/images/monsters/fourth_act/dark/action_frames/dark_action.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	ink.shader = preload("ink.gdshader")
	surface.next_pass = ink
	model.get_node("Dark/Skeleton3D/Nocturne").material_override = surface

	var enamel := ShaderMaterial.new()
	enamel.shader = preload("syzygy.gdshader")
	for mesh: MeshInstance3D in effects.get_children():
		mesh.hide()
		mesh.material_override = enamel
	model.add_child(effects)
	mount(model, Vector2i(1088, 1360), 12.0, 52.0)
	body.position.y = -25.0
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("soften_ink", true)


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		keys = CURVES.data.clips[clip].keys
		if layer:
			layer.hide()
			if shape >= 0:
				layer.set_blend_shape_value(shape, 0.0)
		layer = effects.get_node_or_null("FX_" + clip)
		shape = -1

	var last := keys.size() - 1
	var i := mini(floori(frame), last)
	var j := mini(i + 1, last)
	for channel in CURVES.data.channels.size():
		var value := lerpf(keys[i][channel], keys[j][channel], frame - i)
		var param: String = CURVES.data.channels[channel]
		surface.set_shader_parameter(param, value)
		if param in ["dissolve", "flash", "veil"]:
			ink.set_shader_parameter(param, value)

	# Each active exposure is one absolute shape. The rest mesh is never drawn.
	if layer:
		var key := layer.find_blend_shape_by_name("F%02d" % roundi(frame))
		if key == shape:
			return
		if shape >= 0:
			layer.set_blend_shape_value(shape, 0.0)
		shape = key
		layer.visible = shape >= 0
		if shape >= 0:
			layer.set_blend_shape_value(shape, 1.0)


func cast_contact() -> float:
	# The rig supplies the caster effects. Reserve one frame for the native pre-hit wait.
	return windup_seconds() - 1.0 / FPS


func owns_impact() -> bool:
	return clip == "VeilReform"
