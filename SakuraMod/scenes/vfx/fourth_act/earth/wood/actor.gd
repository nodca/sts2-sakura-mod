extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const CURVES := preload("curves.json")
var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var leaves: MeshInstance3D


func _ready():
	contacts["TwiningStrike"] = [19]
	contacts["VitalSprout"] = [33]
	var model := preload("Wood.glb").instantiate()
	var skeleton := model.get_node("Wood/Skeleton3D")
	surface.shader = preload("canopy.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/wood/wood.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	# Loose leaves share the palette, but not the body's dissolve or enlarged ink shell.
	leaves = skeleton.get_node("Loose leaves")
	leaves.material_override = surface.duplicate()
	ink.shader = preload("ink.gdshader")
	surface.next_pass = ink
	skeleton.get_node("Dryad").material_override = surface
	# 200 portrait pixels per Blender unit at the fourth-act standee scale.
	mount(model, Vector2i(1088, 1360), 12.0, 200.0 * 0.28)
	body.position.y = -24.0 # Keep the train above the health bar without moving the hitbox.


func pose(frame: float):
	super.pose(frame)
	leaves.visible = clip == "Death"
	var keys: Array = CURVES.data[clip]
	var i := mini(floori(frame), keys.size() - 1)
	var j := mini(i + 1, keys.size() - 1)
	for channel in 3:
		var value := lerpf(keys[i][channel], keys[j][channel], frame - i)
		var param: String = ["blink", "bloom", "autumn"][channel]
		surface.set_shader_parameter(param, value)
		if param == "autumn":
			ink.set_shader_parameter(param, value)
