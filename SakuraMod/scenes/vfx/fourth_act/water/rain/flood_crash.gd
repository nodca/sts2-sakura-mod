extends Node2D
# Rain's great wave comes down on the target. Origin: the floor under them.

const Water := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/water.gd")
# How her rig hands the wave over: where its crest stands, its height, curl, trail and clock.
const CREST := 105.0
const HEIGHT := 560.0
const CURL := 0.95
const TAIL := 0.8
const CLOCK := 1.25
# x, lean, length, half width, bend; the long ones stand at the sides so the target reads.
const TONGUES := [
	[-120, -0.50, 400, 46, -0.5], [130, 0.42, 370, 44, 0.6], [-60, -0.20, 500, 42, -0.4], [66, 0.16, 460, 40, 0.5],
	[-190, -0.85, 300, 38, -0.7], [195, 0.80, 270, 36, 0.7], [-160, -0.62, 190, 34, -0.7], [160, 0.60, 180, 34, 0.7],
	[-250, -1.0, 210, 32, -0.6], [255, 0.95, 190, 30, 0.6], [-36, -0.30, 190, 30, -0.7], [40, 0.32, 180, 30, 0.7]
]

var age := 0.0
var sea := Water.new()


func _ready():
	add_child(sea)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	sea.wipe()
	var spread := 1.0 - pow(1.0 - clampf(age / 0.45, 0.0, 1.0), 2.5)
	var ebb := smoothstep(0.75, 1.5, age)
	sea.pool(Vector2(0, 4), 430.0 * spread * (1.0 - 0.45 * ebb), age, 0.85 * (1.0 - ebb))
	for i in 3:
		var t := (age - 0.25 - 0.22 * i) / 0.8
		if t > 0.0 and t < 1.0:
			sea.ripple(Vector2(-60 + 70 * i, 6), 90.0 + 330.0 * t, 0.8 * (1.0 - t))
	var fall := clampf(age / 0.22, 0.0, 1.0)
	if fall < 1.0:
		sea.wave(Vector2(CREST - 130.0 * fall, 0), HEIGHT * (1.0 - fall * fall), CURL + 0.12 * fall, CLOCK + age, TAIL)
	# Thrown up where it struck.
	for i in TONGUES.size():
		var it: Array = TONGUES[i]
		var t := (age - 0.03 - 0.012 * ((i * 3) % 5)) / 0.62
		if t <= 0.0 or t >= 1.0:
			continue
		var rise := 1.0 - pow(1.0 - minf(t / 0.32, 1.0), 2.5)
		var sink := smoothstep(0.38, 1.0, t)
		sea.flash = 0.8 * (1.0 - smoothstep(0.0, 0.16, t))
		sea.tongue(Vector2(it[0] * (1.0 + 0.35 * t), 4), it[1] * (1.0 + 0.25 * t), it[2] * rise * (1.0 - sink), it[3] * (1.0 - 0.6 * sink), it[4] * (1.0 + t))
	sea.flash = 0.0
	var foam: Array[Vector3] = []
	for i in 31:
		var side := (i - 15) / 15.0
		var r := fposmod(i * 0.618, 1.0)
		var swell := sin(PI * pow(clampf((age - 0.02 * r) / (0.75 + 0.3 * r), 0.0, 1.0), 0.45))
		foam.append(Vector3(side * (110.0 + 250.0 * spread), 8.0 - 74.0 * swell * r * (1.0 - side * side) * (1.0 - smoothstep(0.1, 0.5, age)) + 30.0 * sin(i * 2.4) * smoothstep(0.3, 0.8, age), (24.0 + 26.0 * r) * swell))
	sea.puffs(foam, Water.FOAM)
	sea.gleam(Vector2(-10, -230), 240.0 * sin(PI * clampf(age / 0.17, 0.0, 1.0)), 0.3)
	sea.spatter(Vector2(0, -60), age - 0.03, 26, 1050.0, 46.0, -PI * 0.94, -PI * 0.06, 14.0, 1.05, 3)
	sea.spatter(Vector2(0, -230), age - 0.02, 12, 620.0, 34.0, -PI * 1.1, PI * 0.1, 14.0, 0.8, 40)
	sea.done()
