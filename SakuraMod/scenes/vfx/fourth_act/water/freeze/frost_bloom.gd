extends Node2D
# Where Freeze's cold breath arrives: crystals shoot up round the target's feet, hold it for a
# moment and fall to pieces. Origin: the floor under the target.

const Crystal := preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/crystal.gd")
# x, y, lean, length, half width; drawn back to front, the front kept low so the target reads.
const CLUSTER := [
	[-128, -8, -0.34, 235, 27], [122, -8, 0.30, 205, 25], [-82, -4, -0.14, 300, 31], [80, -4, 0.12, 262, 29],
	[-176, 2, -0.70, 130, 20], [172, 2, 0.66, 118, 19], [-46, 8, -0.24, 126, 21], [44, 8, 0.28, 108, 19], [0, 12, 0.04, 82, 17]
]
const BREAK := 0.52

var age := 0.0
var ice := Crystal.new()


func _ready():
	add_child(ice)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	ice.wipe()
	var t := age - BREAK
	ice.fade = 1.0 - smoothstep(0.2, 0.7, t)
	ice.hoar(Vector2.ZERO, 250.0, 1.0 - pow(1.0 - clampf(age / 0.18, 0.0, 1.0), 2.0), 13, 2)
	ice.fade = 1.0
	for i in CLUSTER.size():
		var it: Array = CLUSTER[i]
		var foot := Vector2(it[0], it[1])
		var broke := t - 0.012 * ((i * 5) % 9)
		if broke < 0.0:
			var grown := clampf((age - 0.008 * absf(it[0]) * 0.1) / 0.11, 0.0, 1.0)
			# Past its length and back.
			var length: float = it[3] * (1.0 + 2.4 * pow(grown - 1.0, 3.0) + 1.4 * pow(grown - 1.0, 2.0))
			ice.flash = 0.9 * (1.0 - smoothstep(0.03, 0.15, age)) + 0.5 * smoothstep(-0.06, 0.0, broke)
			ice.prism(foot, it[2], length, it[4] * (0.55 + 0.45 * grown), 0.35 if i % 2 else -0.25)
			ice.flash = 0.0
		else:
			for k in 3:
				ice.debris(foot + Crystal.up(it[2]) * it[3] * (0.2 + 0.28 * k), broke, 2, 190.0, it[4] * 1.05, -PI * 0.95, -PI * 0.05, 12.0, 0.52, i * 9 + k * 3)
	ice.gleam(Vector2(-10, -285), 170.0 * sin(PI * clampf(age / 0.2, 0.0, 1.0)), 0.25)
	ice.debris(Vector2(0, -190), age, 11, 330.0, 22.0, -PI * 1.1, PI * 0.1, 12.0, 0.6, 60)
	ice.done()
