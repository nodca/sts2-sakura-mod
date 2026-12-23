extends Node2D
# Dash's claws, drawn through the target the way it passes: right to left.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const LILAC: Dictionary[StringName, Color] = {&"ice": Color(0.91, 0.89, 1.0), &"cyan": Color(0.68, 0.62, 0.98),
	&"deep": Color(0.38, 0.26, 0.66)}
const MINT: Dictionary[StringName, Color] = {&"ice": Color(0.82, 1.0, 0.96), &"cyan": Color(0.45, 0.92, 0.88),
	&"deep": Color(0.16, 0.54, 0.66)}
const REACH := 235.0

var coat := Brush.new()
var air := Brush.new()
var age := 0.0


func _ready():
	coat.tint = LILAC
	air.tint = MINT
	add_child(air)
	add_child(coat)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	coat.wipe(age)
	air.wipe(age)
	for i in 3:
		var t := age - i * 0.022
		var y := (i - 1) * 52.0
		var long := REACH * (1.0 if i == 1 else 0.82)
		var path := Brush.curve(Vector2(long * 0.92, y - 62), Vector2(20, y + 26), Vector2(-long * 1.15, y + 34))
		var head := 1.0 - pow(1.0 - clampf(t / 0.085, 0.0, 1.0), 2.0)
		var tail := pow(clampf((t - 0.09) / 0.26, 0.0, 1.0), 1.4)
		coat.stroke(path, tail, head, (21.0 if i == 1 else 16.0) * (1.0 - smoothstep(0.55, 1.0, tail)), 1.0, 0.56, 0.3, 0.0, 1.0)
	# The gust that follows it through, dragged on past the target.
	for i in 6:
		var t := (age - 0.03 - 0.012 * ((i * 5) % 6)) / 0.3
		if t <= 0.0 or t >= 1.0:
			continue
		var y := -120.0 + 50.0 * i
		var run := 1.0 - pow(1.0 - t, 2.4)
		var path := Brush.curve(Vector2(150, y * 1.15), Vector2(-60, y * 0.7), Vector2(-430 + 34 * (i % 3), y * 1.25))
		air.stroke(path, run * 0.9 - 0.35, run * 1.05, (9.0 - 3.0 * (i % 2)) * (1.0 - smoothstep(0.35, 1.0, t)), 1.0, 0.72, 0.6, 0.0, signf(y + 1.0))
	coat.done()
	air.done()
