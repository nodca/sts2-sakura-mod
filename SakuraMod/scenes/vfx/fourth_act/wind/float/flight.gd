extends Node2D
# The balloon on its way to Windy. It waits there, swelling, until her block is up.

const Envelope := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/envelope.gd")
const Brush := Envelope.Brush
const AUTHORED := 0.45
# The wait that ends CreatureCmd.GainBlock, standard and Fast.
const BLOCK := 0.25
const BLOCK_FAST := 0.1

var air := Brush.new()
var balloon := Envelope.new()
var age := 0.0
var been: Array[Vector2] = []


func _ready():
	air.tint = Envelope.AIR
	add_child(air)
	add_child(balloon)
	balloon.blow(Vector2.ZERO, Envelope.SMALL, 0.0)


func _process(delta: float):
	age += delta
	var travel: float = get_meta("travel_time")
	var wait := (age - travel) / (BLOCK if travel > AUTHORED * 0.9 else BLOCK_FAST)
	been.append(global_position)
	air.wipe(age)
	if wait < 1.1:
		var swell := smoothstep(0.0, 1.0, wait)
		balloon.blow(Vector2(0, 5.0 * sin(age * 11.0) * (1.0 - swell)), lerpf(Envelope.SMALL, Envelope.SWOLLEN, swell),
			age * 2.4, 0.07 * sin(age * 16.0) * (1.0 - swell))
		trail(clampf(wait, 0.0, 1.0))
	else:
		balloon.hide()
	air.done()


# Two ribbons wound round the way it came, and a third beneath that bears it up.
func trail(gone: float):
	if been.size() < 3:
		return
	var way := PackedVector2Array()
	for at in been:
		way.append(to_local(at))
	for i in 3:
		var path := PackedVector2Array()
		for k in 33:
			var s := k / 32.0 * (way.size() - 1)
			var j := mini(floori(s), way.size() - 2)
			var across := (way[j + 1] - way[j]).orthogonal().normalized() if way[j] != way[j + 1] else Vector2.UP
			var angle := k / 32.0 * 7.0 + i * PI - age * 9.0
			var swing := 30.0 * cos(angle) if i < 2 else 46.0 + 6.0 * cos(angle)
			var side := across * (swing if across.y > 0.0 else -swing)
			path.append(way[j].lerp(way[j + 1], s - j) + side)
		air.stroke(path, maxf(gone, 0.12 * i), 0.96, [11.0, 8.0, 13.0][i] * (1.0 - gone), 1.0, 0.72, 0.8, 0.0, 1.0 if i else -1.0)
