extends "res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd"
# Gold in the floor under Earthy. Origin: her feet. The more Sediment, the farther it has crept
# towards the players and the brighter it burns: how hard the next Tremor will be.
# FourthActStandeeMaterial hands its level to the material.

# End and thickness of each vein at full level.
const VEINS := [[Vector2(-690, 34), 6.0], [Vector2(-560, 6), 4.6], [Vector2(-500, 62), 4.6], [Vector2(330, 26), 4.6], [Vector2(250, 58), 3.6]]

var clock := 0.0
var paths: Array[PackedVector2Array] = []


func _ready():
	for i in VEINS.size():
		var end: Vector2 = VEINS[i][0]
		paths.append(crooked(Vector2(signf(end.x) * (18.0 + 14.0 * i), -16.0), end, 80 + i, 12.0, 42.0))


func _process(delta: float):
	clock += delta
	var level: float = material.get_shader_parameter("level")
	wipe()
	for i in paths.size():
		var beat := 0.5 + 0.5 * sin(clock * 1.7 - i * 0.9)
		rift(paths[i], minf(level * 1.02, 1.0), VEINS[i][1], minf(level * 3.0, 1.0) * (0.24 + 0.34 * level + 0.16 * beat), i, 0.75)
	for i in 14:
		var here := clampf(level * 14.0 - i, 0.0, 1.0)
		var s := fmod(clock / (3.4 + 2.0 * chance(i, 1.0)) + chance(i, 2.0), 1.0)
		var path := paths[i % paths.size()]
		var from := path[mini(roundi(chance(i, 3.0) * level * (path.size() - 1)), path.size() - 1)]
		flake(from + Vector2(16.0 * sin(clock + i), -150.0 * s), 9.0 * here * sin(PI * s), clock * 0.8 + i, cos(clock * 2.6 + i))
	done()
