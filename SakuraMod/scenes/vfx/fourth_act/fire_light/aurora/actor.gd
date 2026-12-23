extends "res://SakuraMod/scenes/vfx/fourth_act/common/cel_actor.gd"


func _ready():
	contacts["Radiance"] = [17]
	contacts["Benediction"] = [22]
	contacts["BenedictionHeal"] = [19]
	contacts["Judgment"] = [32]
	surface.shader = preload("aurora.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/light/light.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	mount_cel(preload("Light.glb").instantiate(), preload("Helios.glb").instantiate(),
			preload("curves.json"), preload("ink.gdshader"),
			preload("helios.gdshader"), "Light/Skeleton3D/Aurora", 51.0)


func owns_impact() -> bool:
	return clip == "BenedictionHeal"
