extends Node2D
# A little cloud of hers over everyone she soaks. Origin: the floor under them.

const Water := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/water.gd")
const PUFFS := [[-78, 8, 34], [-40, -14, 44], [4, -26, 52], [48, -12, 45], [84, 8, 33], [-22, 14, 38], [30, 14, 38]]
const CLOUD_Y := -665.0
const STOP := 0.95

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
	var wet := smoothstep(0.25, 0.6, age) * (1.0 - smoothstep(1.2, 1.65, age))
	rain.pool(Vector2(0, 4), 150.0 * smoothstep(0.22, 0.7, age), age, 0.7 * wet)
	for i in 24:
		var t := fposmod(age * 3.0 + i * 0.618, 1.0)
		var born := age - t / 3.0
		if born < 0.12 or born > STOP:
			continue
		var foot := Vector2(-96.0 + 192.0 * fposmod(i * 0.755, 1.0), 18.0 * fposmod(i * 0.41, 1.0))
		var fallen := lerpf(CLOUD_Y + 20.0, foot.y, t)
		rain.streak(Vector2(foot.x, fallen), Vector2.DOWN, minf(110.0, fallen - CLOUD_Y), 5.0 + i % 3, 0.95)
	for i in 7:
		var t := fposmod(age * 2.4 + i * 0.381, 1.0)
		var born := age - t / 2.4
		if born > 0.4 and born < STOP + 0.25:
			var at := Vector2(-100.0 + 200.0 * fposmod(i * 0.618, 1.0), 2.0 + 14.0 * fposmod(i * 0.27, 1.0))
			rain.ripple(at, 6.0 + 34.0 * t, 0.9 * (1.0 - t))
			rain.spatter(at, t * 0.34, 2, 190.0, 15.0, -PI * 0.75, -PI * 0.25, at.y + 5.0, 0.34, i * 4)
	var cloud: Array[Vector3] = []
	for i in PUFFS.size():
		var it: Array = PUFFS[i]
		var grown := clampf((age - 0.02 * ((i * 3) % 7)) / 0.2, 0.0, 1.0)
		var size := 1.0 + 2.2 * pow(grown - 1.0, 3.0) + 1.2 * pow(grown - 1.0, 2.0)
		size *= 1.0 - smoothstep(0.0, 1.0, (age - 1.0 - 0.03 * ((i * 5) % 7)) / 0.3)
		cloud.append(Vector3(it[0] * lerpf(0.2, 1.0, grown), CLOUD_Y + it[1] * grown + 4.0 * sin(age * 7.0 + i), it[2] * size))
	rain.puffs(cloud, Water.CLOUD, 2.4, CLOUD_Y + 11.0)
	rain.done()
