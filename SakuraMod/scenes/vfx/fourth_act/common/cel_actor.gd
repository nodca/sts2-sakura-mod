extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

# Baked cel actors pair each skeleton clip with material curves and a mesh
# of absolute, frame-indexed exposures. Target hits stay on the native command.
var curves: JSON
var effects: Node3D
var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var keys: Array
var layer: MeshInstance3D
var shape := -1


func mount_cel(model: Node3D, exposures: Node3D, timeline: JSON,
		outline: Shader, enamel_shader: Shader, mesh_path: NodePath, scale_per_unit: float):
	curves = timeline
	effects = exposures
	ink.shader = outline
	surface.next_pass = ink
	model.get_node(mesh_path).material_override = surface

	var enamel := ShaderMaterial.new()
	enamel.shader = enamel_shader
	for mesh: MeshInstance3D in effects.get_children():
		mesh.hide()
		mesh.material_override = enamel
	model.add_child(effects)
	mount(model, Vector2i(1088, 1360), 12.0, scale_per_unit)
	if body.material is ShaderMaterial:
		body.material.set_shader_parameter("soften_ink", true)


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		keys = curves.data.clips[clip].keys
		if layer:
			layer.hide()
			if shape >= 0:
				layer.set_blend_shape_value(shape, 0.0)
		layer = effects.get_node_or_null("FX_" + clip)
		shape = -1

	var last := keys.size() - 1
	var i := mini(floori(frame), last)
	var j := mini(i + 1, last)
	for channel in curves.data.channels.size():
		var value := lerpf(keys[i][channel], keys[j][channel], frame - i)
		var param: String = curves.data.channels[channel]
		surface.set_shader_parameter(param, value)
		if param in ["dissolve", "flash", "veil", "day"]:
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
