extends Node2D
# Over the head of everyone she has put a spell on: the veil comes down and a moon rises.

const Dust := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/dust.gd")

var veil := Dust.new()
var age := 0.0


func _ready():
	add_child(veil)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	veil.wipe(age)
	for i in 3:
		var t := (age - 0.07 * i) / 0.75
		if t <= 0.0 or t >= 1.0:
			continue
		var run := 1.0 - pow(1.0 - t, 1.9)
		# In from her side, over the head and down past the shoulders.
		var path := PackedVector2Array()
		for k in 33:
			var a := lerpf(-0.15, -PI * 1.12, k / 32.0)
			var r := 1.0 + 0.9 * pow(1.0 - k / 32.0, 2.0)
			path.append(Vector2(cos(a) * (112.0 + 26.0 * i) * r, 92.0 + 34.0 * i + sin(a) * (128.0 + 10.0 * i)))
		for k in range(1, 9):
			path.append(path[32] + Vector2(6.0 * sin(k * 0.6), 17.0 * k))
		veil.stroke(path, run * 1.15 - 0.42, run * 1.1, (26.0 - 5.0 * i) * (1.0 - smoothstep(0.55, 1.0, t)), 1.0, 0.72, 0.75, 0.0, -1.0)
	var rise := clampf((age - 0.12) / 0.26, 0.0, 1.0)
	var set_down := smoothstep(0.95, 1.25, age)
	var size := 34.0 * (1.0 + 2.2 * pow(rise - 1.0, 3.0) + 1.2 * pow(rise - 1.0, 2.0)) * (1.0 - set_down)
	veil.crescent(Vector2(0, -56.0 + 10.0 * set_down), size, 0.28 * sin((age - 0.12) * 4.2), 0.42 - 0.25 * set_down)
	for i in 6:
		veil.falling_star(Vector2(-105 + 42 * i, -18 - 26 * ((i * 5) % 3)), Vector2(-12, 120 + 14 * (i % 3)),
			(age - 0.16 - 0.08 * ((i * 5) % 6)) / 0.7, 11.0 + 4.0 * (i % 3), i)
	veil.done()
