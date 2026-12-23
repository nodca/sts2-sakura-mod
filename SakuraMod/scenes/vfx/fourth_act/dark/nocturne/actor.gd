extends "res://SakuraMod/scenes/vfx/fourth_act/common/cel_actor.gd"


func _ready():
	contacts["Envelop"] = [21]
	contacts["Nightfall"] = [17]
	contacts["VeilReform"] = [27]
	contacts["EternalNight"] = [38]
	surface.shader = preload("nocturne.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/dark/dark.png"))
	surface.set_shader_parameter("open_arms", preload("res://SakuraMod/images/monsters/fourth_act/dark/action_frames/dark_action.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	mount_cel(preload("Dark.glb").instantiate(), preload("Syzygy.glb").instantiate(),
			preload("curves.json"), preload("ink.gdshader"),
			preload("syzygy.gdshader"), "Dark/Skeleton3D/Nocturne", 52.0)
	body.position.y = -25.0


func owns_impact() -> bool:
	return clip == "VeilReform"
