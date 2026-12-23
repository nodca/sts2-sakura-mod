extends Node2D
# The floor Freeze hovers over has frozen, and a few flakes drift down past her.

const Crystal := preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/crystal.gd")
const FLAKES := 13
const FALL := 640.0

var age := 0.0
var rime := Crystal.new()
var snow := Crystal.new()


func _ready():
	add_child(rime)
	add_child(snow)
	# Never changes, so it is painted once.
	rime.wipe()
	rime.hoar(Vector2(0, 4), 255.0, 1.0, 15, 3, 0.5)
	rime.hoar(Vector2(-135, 14), 110.0, 1.0, 9, 1, 0.5)
	rime.hoar(Vector2(150, 8), 95.0, 1.0, 9, 6, 0.5)
	for it in [[-196, 6, -0.5, 40, 9], [-172, 12, -0.12, 58, 11], [-150, 16, 0.3, 32, 8], [168, 4, -0.2, 36, 8], [192, 8, 0.28, 50, 10], [214, 11, 0.6, 28, 7]]:
		rime.prism(Vector2(it[0], it[1]), it[2], it[3], it[4])
	rime.done()


func _process(delta: float):
	age += delta
	snow.wipe()
	for i in FLAKES:
		var t := fposmod(age / (6.0 + i % 4) + i * 0.381, 1.0)
		var at := Vector2(-290.0 + fposmod(i * 0.618, 1.0) * 580.0 + 26.0 * sin(age * 0.9 + i * 2.0), -FALL * (1.0 - t))
		snow.fade = smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.88, 1.0, t)) * 0.85
		var arm := 5.0 + 3.0 * (i % 3)
		for k in 3:
			var way := Vector2.from_angle(age * 0.5 + i + k * PI / 3.0) * arm
			snow.line([at - way, at + way], Crystal.LIGHT, 1.7)
	snow.done()
