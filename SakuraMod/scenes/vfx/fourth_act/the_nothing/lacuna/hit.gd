extends "void.gd"
# Her ball reaches someone: it swells over them, holds them out of the picture for a beat and
# closes, and they are inked back in. The rig sizes and places it (style_impact); alone it is
# the heavy blow.

@export var ball_radius := HEAVY_BALL
@export var hole := HEAVY_HOLE
@export var hold := 0.27
@export var close := 0.36
const OPEN := 0.10
# Where it opens, from the target's centre.
var at := CHEST
var age := 0.0


func _ready():
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	wipe(age)
	var open := clampf(age / OPEN, 0.0, 1.0)
	# Overshoots a little, then settles.
	var swell := 1.0 - pow(1.0 - open, 2.5) + 0.07 * sin(clampf(age / (OPEN * 2.4), 0.0, 1.0) * PI)
	var shut := clampf((age - hold) / close, 0.0, 1.0)
	shut = shut * shut * (3.0 - 2.0 * shut)
	draw_in(at, age / (hold + close * 0.5), hole * 0.92, hole * 1.9, 17 if hole > LAST_HOLE else 10, hole * 0.036)
	ball(at, lerpf(ball_radius, hole, swell), Vector2.LEFT, 0.7 * (1.0 - open), shut, exp(-age * 9.0))
	done()
