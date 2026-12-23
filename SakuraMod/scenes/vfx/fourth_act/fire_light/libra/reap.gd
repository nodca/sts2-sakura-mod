extends "res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/cut.gd"
# Where the moon's blade went through: a gash as curved as the crescent, in the light of the moon.

@export var bow := -74.0
@export var wide := 38.0


func _ready():
	super._ready()
	gash.material.set_shader_parameter("bow", bow)
	gash.material.set_shader_parameter("wide", wide)
	# The middle of the bow, not its string, lies where the blade passes.
	for layer: Node2D in [gash, sparks]:
		layer.position.y = bow * 0.7
