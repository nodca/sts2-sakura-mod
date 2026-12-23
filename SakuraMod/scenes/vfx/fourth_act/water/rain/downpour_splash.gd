extends Node2D
# The cloud her rig gathered bursts over the target: one blow of water, then hard rain.
# Origin: the floor under them.

const Water := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/water.gd")
# Where the underside of the cloud is, and how the rain slants.
const CLOUD_Y := -655.0
const WIDTH := 170.0
const SLANT := Vector2(-0.16, 0.987)
const RAIN := 0.85

var age := 0.0
var rain := Water.new()


func _ready():
	add_child(rain)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	rain.wipe()
	var grown := 1.0 - pow(1.0 - clampf(age / 0.3, 0.0, 1.0), 2.0)
	var dry := smoothstep(RAIN, RAIN + 0.45, age)
	rain.pool(Vector2(0, 4), 260.0 * grown, age, 0.75 * (1.0 - dry))
	for i in 16:
		var t := fposmod(age * 2.3 + i * 0.381, 1.0)
		if age - t / 2.3 < 0.0 or age - t / 2.3 > RAIN:
			continue
		var at := Vector2(-250.0 + 500.0 * fposmod(i * 0.618, 1.0), -14.0 + 34.0 * fposmod(i * 0.27, 1.0))
		rain.ripple(at, 8.0 + 46.0 * t, 0.9 * (1.0 - t))
		rain.spatter(at, t * 0.36, 3, 230.0, 17.0, -PI * 0.8, -PI * 0.2, at.y + 6.0, 0.36, i * 5)
	for i in 46:
		var t := fposmod(age * 4.6 + i * 0.618, 1.0)
		var born := age - t / 4.6
		if born < -0.06 or born > RAIN:
			continue
		var foot := Vector2(-270.0 + 540.0 * fposmod(i * 0.755, 1.0), 26.0 * fposmod(i * 0.41, 1.0))
		var fallen := lerpf(CLOUD_Y, foot.y, t)
		rain.streak(Vector2(foot.x + SLANT.x / SLANT.y * (fallen - foot.y), fallen), SLANT, minf(210.0, fallen - CLOUD_Y), 4.0 + i % 4, 0.85)
	# The blow itself: its end drops out of the cloud and into the floor.
	var tail := clampf((age - 0.07) / 0.19, 0.0, 1.0)
	rain.flash = 0.6 * (1.0 - smoothstep(0.02, 0.12, age))
	rain.column(Vector2(0, lerpf(CLOUD_Y, 0.0, tail * tail)), Vector2.ZERO, WIDTH * (1.0 - 0.45 * tail), age + 0.8, minf(tail * 8.0, 1.0))
	for i in 10:
		var side := (i - 4.5) / 4.5
		var t := (age - 0.01 * (i % 3)) / 0.46
		if t > 0.0 and t < 1.0:
			rain.tongue(Vector2(side * (90.0 + 60.0 * t), 6), side * 1.0, (150.0 + 90.0 * absf(sin(i * 2.3))) * sin(PI * pow(t, 0.5)), 26.0 * (1.0 - 0.6 * t), side * 0.9)
	rain.flash = 0.0
	var foam: Array[Vector3] = []
	for i in 19:
		var side := (i - 9) / 9.0
		foam.append(Vector3(side * (70.0 + 130.0 * grown), 6.0 + 5.0 * sin(i * 2.1), (18.0 + 17.0 * absf(sin(i * 4.7))) * sin(PI * pow(clampf(age / 0.6, 0.0, 1.0), 0.45))))
	rain.puffs(foam, Water.FOAM)
	rain.spatter(Vector2(0, -20), age, 16, 760.0, 36.0, -PI * 0.92, -PI * 0.08, 14.0, 0.8, 9)
	rain.done()
