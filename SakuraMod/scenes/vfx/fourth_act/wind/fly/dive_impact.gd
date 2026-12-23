extends Node2D
# Fly passes through its target: three talon cuts, then the air it dragged along rolls out over
# the ground. The origin is at the target's feet.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const BODY := Vector2(0, -190)

var brush := Brush.new()
var age := 0.0


func _ready():
	add_child(brush)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	brush.wipe(age)
	brush.sweep_ground(Vector2.ZERO, age / 0.85, 330.0, 0.3)
	for i in 3:
		var t := age - i * 0.018
		var shift := Vector2(18 * (i - 1), 62 * (i - 1))
		var path := Brush.curve(BODY + shift + Vector2(270, -110), BODY + shift + Vector2(-10, 62), BODY + shift + Vector2(-330, -36))
		var head := clampf(t / 0.075, 0.0, 1.0)
		var tail := pow(clampf((t - 0.07) / 0.3, 0.0, 1.0), 1.4)
		brush.stroke(path, tail, head, 24.0 if i == 1 else 14.0, 1.0, 0.55, 0.45, 0.4, 1.0)
	for i in 7:
		var life := (age - 0.03) / (0.9 + 0.05 * (i % 3))
		if life <= 0.0 or life >= 1.0:
			continue
		var out := 1.0 - pow(1.0 - life, 2.8)
		var angle := PI + (i - 3) * 0.33
		var at := BODY + Vector2.from_angle(angle) * (90 + 260 * out) + Vector2(sin(life * 7.0 + i) * 16, 150 * life * life)
		brush.feather(at, angle + i + life * (3.0 - i % 4 * 1.8), 0.34 + 0.06 * (i % 3), 1.0 - smoothstep(0.6, 1.0, life), cos(life * 8.0 + i))
	brush.done()
