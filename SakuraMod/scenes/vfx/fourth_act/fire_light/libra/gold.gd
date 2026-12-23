extends RefCounted
# Dresses the parts of the scale in their painted metal.

const GOLD := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/gold.gdshader")
const RAMPS := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/ramps.png")
# The rows of ramps.png by the names of the Blender materials.
const ROWS := {"Gold leaf": 0, "Orichalcum": 0, "High gold": 1, "Reflected bronze": 2, "Antique gold": 2, "Living amber": 3, "Seal": 4}
const FLAT := {"Aubergine line": Color("1e1129"), "Specular": Color("fffbe6")}

var paints: Array[ShaderMaterial] = []


func dress(part: MeshInstance3D, place: Vector3):
	for i in part.mesh.get_surface_count():
		var named := part.mesh.surface_get_material(i).resource_name
		var paint := ShaderMaterial.new()
		paint.shader = GOLD
		paint.set_shader_parameter("ramps", RAMPS)
		if FLAT.has(named):
			paint.set_shader_parameter("flat_color", FLAT[named])
		else:
			paint.set_shader_parameter("row", float(ROWS[named]))
		paint.set_shader_parameter("place", place)
		part.set_surface_override_material(i, paint)
		paints.append(paint)


func put(parameter: String, value: Variant):
	for paint in paints:
		paint.set_shader_parameter(parameter, value)
