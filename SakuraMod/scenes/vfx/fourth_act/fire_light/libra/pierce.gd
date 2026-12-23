extends Node2D
# Where the sun's long ray went through. Origin: the middle of a target. A sun of flat rays opens round the
# wound, long ones on the side the ray comes out, and burns away from the inside.

const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const RAYS := 16
const WARM := 0.25

# The way the ray went.
@export var angle := PI

var age := 0.0
var light := Steel.new()


func _ready():
	add_child(light)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	light.wipe()
	var open := 1.0 - pow(1.0 - clampf(age / 0.13, 0.0, 1.0), 3.0)
	var burnt := smoothstep(0.10, 0.46, age)
	if burnt < 1.0:
		for shade in [2, 1, 0]:
			for i in RAYS:
				ray(i, open, burnt, shade)
	for i in 26:
		var life := lerpf(0.22, 0.55, Steel.chance(i, 1.0))
		var k := age / life
		if k >= 1.0:
			continue
		var way := Vector2.from_angle(angle + (Steel.chance(i, 2.0) - 0.5) * (1.1 if i % 4 else 5.0))
		var far := lerpf(120.0, 420.0, Steel.chance(i, 3.0)) * (1.0 - pow(1.0 - k, 2.4))
		light.splinter(way * far + Vector2(0, 90.0 * k * k), way, lerpf(40.0, 100.0, Steel.chance(i, 4.0)) * (1.0 - k), 4.6 * (1.0 - k * 0.7), WARM)
	light.glint(Vector2.ZERO, 190.0 * sin(PI * clampf(age / 0.2, 0.0, 1.0)), 0.35, WARM)
	light.done()


# Straight rays and flames in turn, like those of the sun itself, one shade inside the other.
func ray(i: int, open: float, burnt: float, shade: int):
	var turn := TAU * i / RAYS
	var ahead := 0.5 + 0.5 * cos(turn)
	var far: float = lerpf(74.0, 126.0, Steel.chance(i, 5.0)) * (1.0 + 1.1 * pow(ahead, 3.0)) * open * [0.72, 0.88, 1.0][shade]
	var near := lerpf(16.0, far, burnt)
	var half: float = [3.4, 7.0, 10.5][shade] * (1.0 - burnt * 0.8)
	var out := Vector2.from_angle(angle + turn)
	var bend := out.orthogonal() * (0.0 if i % 2 else 13.0 * (1.0 if i % 4 else -1.0))
	var color: Color = Steel.tone(shade, WARM + (0.3 if shade == 2 else 0.0))
	const STEPS := 6
	for k in STEPS:
		var a := float(k) / STEPS
		var b := float(k + 1) / STEPS
		var p := out * lerpf(near, far, a) + bend * sin(a * TAU)
		var q := out * lerpf(near, far, b) + bend * sin(b * TAU)
		var w := out.orthogonal() * half
		light.face([p + w * (1.0 - a), q + w * (1.0 - b), q - w * (1.0 - b), p - w * (1.0 - a)], [color, color, color, color])
