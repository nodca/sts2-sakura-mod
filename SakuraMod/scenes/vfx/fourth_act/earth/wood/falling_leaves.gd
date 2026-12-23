extends "res://SakuraMod/scenes/vfx/fourth_act/earth/wood/grove.gd"
# The leaves that come down over the whole room while Wood stands. Origin: the middle of the
# bottom edge. The more of the players' cards are gone, the more leaves: FourthActStandeeMaterial
# hands its level to the material, and each leaf grows in or shrinks away on its own.

const COUNT := 30
const TOP := -1140.0
const FLOOR := -170.0

var clock := 40.0


func _process(delta: float):
	clock += delta
	var level: float = material.get_shader_parameter("level")
	wipe()
	for i in COUNT:
		var here := clampf(level * COUNT - i, 0.0, 1.0)
		if here <= 0.0:
			break
		var run := clock / (7.0 + 4.5 * chance(i, 0.4)) + chance(i, 1.3)
		var s := fmod(run, 1.0)
		# A new place each time it falls.
		var lap := i + 31 * int(run)
		var land := FLOOR + 130.0 * chance(lap, 3.7)
		var rock := clock * (1.5 + chance(i, 2.1)) + i
		var p := Vector2(lerpf(-1000.0, 1250.0, chance(lap, 5.9)) - 330.0 * s + 46.0 * sin(rock), lerpf(TOP, land, s) + 14.0 * cos(rock * 2.0))
		var size := (38.0 + 28.0 * chance(i, 6.1)) * here * (1.0 - smoothstep(0.94, 1.0, s))
		leaf(p, Vector2.from_angle(PI * 0.62 + 0.75 * cos(rock) + 0.5 * chance(i, 7.7)), size, i % 4, sin(rock * 0.9 + 1.2), 0.16)
	done()
