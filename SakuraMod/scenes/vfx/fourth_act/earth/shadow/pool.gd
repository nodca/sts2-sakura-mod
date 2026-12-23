extends Node2D
# The dark Shadow stands in. Origin: the floor under it; the train of its cloak lies to the right.

const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/umbra.gd")
const WISPS := 5

var age := 0.0
var dark := Umbra.new()


func _ready():
	add_child(dark)


func _process(delta: float):
	age += delta
	dark.wipe()
	dark.pool(Vector2(8, 0), 226.0, age, 4, 0.4)
	# Now and then a piece of it comes loose and rises past the cloak.
	for i in WISPS:
		var t := fposmod(age / (3.6 + 0.5 * i) + i * 0.381, 1.0)
		var at := Vector2(-205.0 + fposmod(i * 0.618, 1.0) * 430.0 + 16.0 * sin(age * 1.3 + i * 2.0), -190.0 * t)
		dark.scrap(at, 17.0 * sin(PI * t), -PI * 0.5 + 0.6 * sin(age * 1.7 + i))
	dark.done()
