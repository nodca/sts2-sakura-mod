extends "res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd"
# Where a pan struck the deck: it cracks under the weight, light leaps from the cracks and splinters fly.
# Origin: the point of impact.

const CRACKS := 11
const LASTS := 1.5

var heat := 0.25
var size := 1.0
var age := INF


func strike(at: Vector2, how_hard: float, warmth: float):
	position = at
	size = how_hard
	heat = warmth
	age = 0.0


func _process(delta: float):
	if age > LASTS:
		return
	age += delta
	wipe()
	if age < LASTS:
		var open := 1.0 - pow(1.0 - clampf(age / 0.09, 0.0, 1.0), 2.0)
		var shut := smoothstep(0.75, LASTS, age)
		for i in CRACKS:
			crack(i, open, shut)
		leap()
	done()


# Black in the deck, with its light still in it at first.
func crack(i: int, open: float, shut: float):
	var turn := TAU * (i + 0.7 * chance(i, 1.0)) / CRACKS
	var far := lerpf(130.0, 330.0, chance(i, 2.0)) * size * open
	var out := Vector2.from_angle(turn)
	var points := PackedVector2Array()
	const BENDS := 6
	for k in BENDS + 1:
		var u := float(k) / BENDS
		var off := out.orthogonal() * (chance(i * 7 + k, 3.0) - 0.5) * 70.0 * size * sin(PI * minf(u * 1.4, 1.0))
		points.append(flat(out * far * u + off * open))
	for k in BENDS:
		var wide := 7.5 * size * (1.0 - float(k) / BENDS) * (1.0 - shut) + 0.4
		var next := wide * (1.0 - 1.0 / (BENDS - k))
		var a := points[k]
		var b := points[k + 1]
		quad(a, b, wide + 2.0, next + 2.0, Color(tone(3, heat), 0.9 * (1.0 - shut)))
		quad(a, b, wide * 0.55, next * 0.55, Color(tone(1, heat), 1.0 - smoothstep(0.12, 0.6, age)))


func quad(a: Vector2, b: Vector2, wide: float, next: float, color: Color):
	if color.a > 0.02:
		face([a + Vector2(0, wide * 0.5), b + Vector2(0, next * 0.5), b - Vector2(0, next * 0.5), a - Vector2(0, wide * 0.5)], [color, color, color, color])


func leap():
	# Light bursts from the point of impact, low and wide.
	for i in 15:
		var life := lerpf(0.13, 0.30, chance(i, 4.0))
		var k := age / life
		if k >= 1.0:
			continue
		var turn := -PI * (0.04 + 0.92 * (i + 0.8 * chance(i, 5.0)) / 15.0)
		var out := Vector2(cos(turn), sin(turn) * 0.62)
		var tall := lerpf(150.0, 400.0, chance(i, 6.0)) * size * (1.0 - 0.45 * absf(sin(turn)))
		var tip := out * tall * (1.0 - pow(1.0 - minf(k * 1.6, 1.0), 3.0))
		var foot := tip * lerpf(0.06, 0.8, k * k)
		var wide := out.orthogonal() * lerpf(7.0, 17.0, chance(i, 11.0)) * size * (1.0 - k)
		var waist := foot.lerp(tip, 0.25)
		face([foot, waist + wide, tip], [tone(0, heat), tone(1, heat), tone(1, heat)])
		face([foot, tip, waist - wide], [tone(1, heat), tone(2, heat), tone(2, heat)])
	for i in 30:
		var life := lerpf(0.35, 0.8, chance(i, 7.0))
		var k := age / life
		if k >= 1.0:
			continue
		var speed := Vector2(lerpf(-620.0, 620.0, chance(i, 8.0)), lerpf(-760.0, -180.0, chance(i, 9.0))) * size
		var at := speed * age + Vector2(0, 900.0 * age * age)
		splinter(at, (speed + Vector2(0, 1800.0 * age)).normalized(), lerpf(24.0, 62.0, chance(i, 10.0)) * (1.0 - k), 4.2 * (1.0 - k * 0.7), heat)
