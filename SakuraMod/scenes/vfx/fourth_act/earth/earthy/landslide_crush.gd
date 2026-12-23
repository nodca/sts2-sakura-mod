extends Node2D
# Earthy's Landslide. Origin: the floor under a target. The rig's wave of stone has run up to
# it; here it stands up on both sides, falls shut over whoever is between and goes under.

const Geode := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd")
const SHUT := 0.09
const HELD := 0.62
# Foot, lean when shut, height, half width: the farther wall first.
const WALL := [
	[Vector2(196, -14), -0.40, 300.0, 34.0], [Vector2(-188, -14), 0.42, 270.0, 32.0],
	[Vector2(150, -6), -0.52, 390.0, 40.0], [Vector2(-146, -6), 0.50, 350.0, 38.0],
	[Vector2(214, 10), -0.24, 170.0, 30.0], [Vector2(-212, 10), 0.24, 150.0, 28.0],
	[Vector2(104, 8), -0.46, 270.0, 34.0], [Vector2(-100, 8), 0.46, 240.0, 32.0],
	[Vector2(48, 16), -0.20, 130.0, 30.0], [Vector2(-52, 16), 0.24, 118.0, 28.0], [Vector2(0, 20), 0.04, 92.0, 26.0],
]

var age := 0.0
var geode := Geode.new()


func _ready():
	add_child(geode)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	geode.wipe()
	var heat := 1.0 - smoothstep(HELD, HELD + 0.45, age)
	for i in 6:
		var way := Vector2.from_angle(0.2 + i * TAU / 6.0) * Vector2(1.0, 0.24)
		geode.rift(Geode.crooked(Vector2.ZERO, way * 330.0, i + 50, 9.0, 40.0), smoothstep(-0.02, 0.10, age), 15.0, heat, i, 0.8)
	var shut := pow(clampf((age + 0.02) / SHUT, 0.0, 1.0), 1.5)
	# It grinds once more after it has closed.
	shut += 0.10 * sin(PI * clampf((age - SHUT) / 0.10, 0.0, 1.0))
	for i in WALL.size():
		var it: Array = WALL[i]
		var up := lerpf(0.55, 1.0, minf(shut, 1.0)) * (1.0 - smoothstep(HELD + 0.02 * i, HELD + 0.34 + 0.02 * i, age))
		geode.crystal(it[0], it[1] * lerpf(-0.12, 1.0, shut), it[2] * up, it[3], i + 60, heat)
	var t := age - SHUT * 0.8
	var heart := Vector2(0, -250)
	geode.rays(heart, t, 470.0, 13, 0.22, 2)
	geode.flare(heart, 260.0 * (1.0 - smoothstep(0.0, 0.18, t)) if t > 0.0 else 0.0, 0.2)
	geode.rubble(heart, t, 24, 820.0, 19.0, 1.0, 11, Vector2(120, 160), 7)
	geode.flakes(heart, t, 18, 380.0, 13.0, 1.0, 5)
	geode.rubble(Vector2(0, -10), age - HELD, 12, 330.0, 12.0, 0.6, 21, Vector2(220, 8), 2)
	geode.done()
