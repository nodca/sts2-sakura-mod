extends Polygon2D
# One balloon of air. Float blows it between its ropes, sends it to Windy, and it swells round her.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
# Half its height as it leaves Float, once it has waited at Windy, and round her.
const SMALL := 62.0
const SWOLLEN := 96.0
const WHOLE := 285.0
# The wind that carries it.
const AIR: Dictionary[StringName, Color] = {&"ice": Color(1.0, 0.98, 0.91), &"cyan": Color(0.68, 0.91, 0.90),
	&"deep": Color(0.32, 0.56, 0.68)}


func _init():
	polygon = PackedVector2Array([Vector2(-0.8, -1.03), Vector2(0.8, -1.03), Vector2(0.8, 1.0), Vector2(-0.8, 1.0)])
	material = ShaderMaterial.new()
	material.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/envelope.gdshader")


# `size` is half its height, `stretch` pulls it taller and narrower.
func blow(at: Vector2, size: float, turn: float, stretch := 0.0, thin := 0.0, sheen := 0.0):
	visible = size > 2.0 and thin < 1.0
	position = at
	scale = Vector2(1.0 - stretch, 1.0 + stretch) * size
	material.set_shader_parameter("turn", turn)
	material.set_shader_parameter("body", remap(clampf(size, SMALL, WHOLE), SMALL, WHOLE, 4.2, 1.0))
	material.set_shader_parameter("thin", thin)
	material.set_shader_parameter("sheen", sheen)
