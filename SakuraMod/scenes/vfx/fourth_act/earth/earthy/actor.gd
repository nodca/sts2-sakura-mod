extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/earthy/earthy.png")
const CURVES := preload("curves.json")
const SECOND_DROP := 18
const CHARGE_LINK := 24

var model: Node3D = preload("Earthy.glb").instantiate()
var effects: Node3D = preload("Orogeny.glb").instantiate()
var terra := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var enamel := ShaderMaterial.new()
var next_hit := 0
var keys: Array
var layer: MeshInstance3D
var shape := -1


func _ready():
	contacts["Tremor"] = 8
	contacts["Rockfall"] = 12
	contacts["RockfallCharge"] = 10
	contacts["Landslide"] = 23
	terra.shader = preload("terra.gdshader")
	terra.set_shader_parameter("portrait", PORTRAIT)
	terra.set_shader_parameter("pigments", preload("pigments.png"))
	ink.shader = preload("ink.gdshader")
	for mat in [terra, ink]:
		mat.set_shader_parameter("faults", preload("fault.png"))
	terra.next_pass = ink
	model.get_node("Earthy/Skeleton3D/Terra").material_override = terra
	enamel.shader = preload("orogeny.gdshader")
	for mesh: MeshInstance3D in effects.get_children():
		mesh.hide()
		mesh.material_override = enamel
	model.add_child(effects)
	# Leave the native hitbox in place and keep the train above the health bar.
	mount(model, Vector2i(1088, 1360), 12.0, 52.0)
	body.position.y = -25.0


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	next_hit = 0
	return true


func contact(index: int) -> bool:
	if index != next_hit or not super.contact(0):
		return false
	next_hit += 1
	if clip == "Rockfall" and next_hit == 1:
		limit = SECOND_DROP - 1
	return true


func _process(delta: float):
	# The second hit's damage wait leads into the exact first pose of Charge.
	# Don't play the solo recovery if a reactive effect delays that transition.
	if clip == "Rockfall" and next_hit == 2:
		var step := delta * FPS * (2.0 if fast_cast else 1.0)
		if cursor < CHARGE_LINK:
			pose(minf(cursor + step, CHARGE_LINK))
	else:
		super._process(delta)


func finish():
	# Instant can resolve both hits without a single process tick.
	if clip == "Rockfall" and next_hit == 2:
		pose(CHARGE_LINK)
		next_hit = 0
	super.finish()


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
		terra.set_shader_parameter(param, value)
		if param == "dissolve":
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
	if clip in ["Tremor", "Rockfall"]:
		return windup_seconds() - 1.0 / FPS
	# The wave travels for 0.42 s before the native hit on frame 23.
	return 12.0 / FPS if clip == "Landslide" else -1.0


func owns_impact() -> bool:
	return clip == "RockfallCharge"
