extends "res://SakuraMod/scenes/vfx/fourth_act/wind/windy/gale.gd"
# On Windy as her block goes up: the balloon swells round her, holds, and thins out into the air.

const Envelope := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/envelope.gd")

# The turn at which a gore, not a seam, is in front of her face.
const SETTLED := PI * 0.75

var balloon := Envelope.new()
var age := 0.0


func _ready():
	for brush in [back, front]:
		brush.ink = Brush.QUILL
		brush.tint = Envelope.AIR
	add_child(balloon)
	move_child(balloon, 1)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	wipe(age)
	var grow := clampf(age / 0.34, 0.0, 1.0)
	# Past its size and back, as cloth does when it fills.
	var full := 1.0 + 2.4 * pow(grow - 1.0, 3.0) + 1.4 * pow(grow - 1.0, 2.0)
	var size := lerpf(Envelope.SWOLLEN, Envelope.WHOLE, full)
	var thin := smoothstep(0.80, 1.25, age)
	balloon.blow(Vector2(0, -24.0 * full - 16.0 * thin), size, lerpf(SETTLED - 1.3, SETTLED, 1.0 - pow(1.0 - minf(age / 0.7, 1.0), 2.0)),
		0.05 * sin(age * 17.0) * exp(-age * 5.0), thin, clampf((age - 0.22) / 0.42, 0.0, 1.0))
	# The wind that fills it sweeps round the front of the cloth, higher each time.
	for i in 3:
		var t := (age - 0.02 - 0.09 * i) / 0.42
		if t <= 0.0 or t >= 1.0:
			continue
		var run := 1.0 - pow(1.0 - t, 1.8)
		var reach := size * float([0.50, 0.72, 0.80][i])
		var path := PackedVector2Array()
		for k in 33:
			var s := k / 32.0
			var a := PI * (1.08 - 1.16 * s)
			path.append(Vector2(cos(a) * reach, size * (0.52 - 0.36 * i - 0.22 * s) + sin(a) * reach * SQUASH))
		front.stroke(path, run * 1.0 - 0.35, run * 1.15, (15.0 - 2.0 * i) * (1.0 - smoothstep(0.5, 1.0, t)), 1.0, 0.66, 0.7)
	front.sweep_ground(Vector2(0, 236), age / 0.6, 230.0, 0.0, 1.0)
	done()
