extends Node2D
# Light rain over the whole room; every streak ends in a ring on the floor.
# Origin: the middle of the screen's lower edge.

const Water := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/water.gd")
const SLANT := Vector2(-0.16, 0.987)
const TOP := -1130.0
# The strip of floor it lands on.
const FAR := -215.0
const NEAR := -20.0
const STREAKS := 84
const FALL := 0.62
const CYCLE := 1.25

var age := 0.0
var rain := Water.new()


func _ready():
	add_child(rain)


func _process(delta: float):
	age += delta
	rain.wipe()
	for i in STREAKS:
		var beat := age / CYCLE + i * 0.618
		var t := fposmod(beat, 1.0) * CYCLE
		# Somewhere else every time round.
		var turn := floorf(beat)
		var depth := fposmod(sin(i * 12.9898 + turn * 4.1) * 437.5, 1.0)
		var foot := Vector2(lerpf(-1000.0, 1000.0, fposmod(sin(i * 78.233 + turn * 7.7) * 437.5, 1.0)), lerpf(FAR, NEAR, depth))
		if t < FALL:
			var y := lerpf(TOP, foot.y, t / FALL)
			rain.streak(Vector2(foot.x + SLANT.x / SLANT.y * (y - foot.y), y), SLANT, 95.0 + 50.0 * depth, 2.6 + 1.8 * depth, 0.5)
		else:
			var u := (t - FALL) / (CYCLE - FALL)
			rain.ripple(foot, (9.0 + 26.0 * u) * (0.7 + 0.6 * depth), 0.6 * (1.0 - u), 1.8)
	rain.done()
