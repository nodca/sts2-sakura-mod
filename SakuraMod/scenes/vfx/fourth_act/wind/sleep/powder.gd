extends Node2D
# At the start of a turn: a moon sails from her wand to above the player, tips over and
# pours its powder down towards the hand, where the chosen card falls asleep.

const Dust := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/dust.gd")
# Her resting wand, seen from her centre.
const WAND := Vector2(-187, 55)
const POUR := 0.75
const OVERHEAD := -318.0

var veil := Dust.new()
var age := 0.0
var been: Array[Vector2] = []


func _ready():
	add_child(veil)


func _process(delta: float):
	age += delta
	var travel: float = get_meta("travel_time")
	var k := clampf(age / travel, 0.0, 1.0)
	var moon := WAND * pow(1.0 - k, 1.6) + Vector2(0, OVERHEAD * smoothstep(0.3, 1.0, k))
	if age <= travel:
		been.append(to_global(moon))
	veil.wipe(age)
	var pour := (age - travel) / POUR
	trail(clampf(pour * 1.8, 0.0, 1.0))
	if pour > 0.0:
		spill(moon, pour)
	var tip := smoothstep(0.0, 0.35, pour)
	veil.crescent(moon + Vector2(0, -14.0 * tip), (20.0 + 16.0 * smoothstep(0.0, 0.3, k) + 12.0 * tip) * (1.0 - smoothstep(0.5, 0.95, pour)),
		0.35 * sin(age * 9.0) * (1.0 - tip) + 1.35 * tip, 0.42)
	veil.done()


func trail(gone: float):
	if been.size() < 4 or gone >= 1.0:
		return
	var way := PackedVector2Array()
	for at in been:
		way.append(to_local(at))
	for i in 2:
		var path := PackedVector2Array()
		for s in 33:
			var u := s / 32.0 * (way.size() - 1)
			var j := mini(floori(u), way.size() - 2)
			path.append(way[j].lerp(way[j + 1], u - j) + Vector2(0, (13.0 if i else -6.0) + 9.0 * sin(s * 0.42 + i * 2.6 - age * 8.0)))
		veil.stroke(path, maxf(gone, 0.25 * i), 0.985, (25.0 - 8.0 * i) * (1.0 - gone), 1.0, 0.82, 0.85, 0.0, 1.0)
	# Stars it drops hang where they fell.
	for i in 7:
		var j := (i + 1) * 2
		if j < way.size():
			veil.falling_star(way[j], Vector2(8, 74), (age - j / 30.0) / 0.6, 12.0 + 3.0 * (i % 3), i)


func spill(moon: Vector2, t: float):
	# Down both sides, so that the player stays in view.
	for i in 6:
		var u := (t - 0.05 * i) / 0.72
		if u <= 0.0 or u >= 1.0:
			continue
		var run := 1.0 - pow(1.0 - u, 1.6)
		var side := 1.0 if i % 2 else -1.0
		var out := 104.0 + 30.0 * (i / 2)
		var path := Dust.curve(moon + Vector2(side * 38, 10), moon + Vector2(side * out * 1.2, 26), Vector2(side * out, 40 + 30 * (i / 2)))
		for k in range(1, 13):
			path.append(path[24] + Vector2(side * 9.0 * sin(k * 0.55), 14.0 * k))
		veil.stroke(path, run * 0.95 - 0.38, run * 1.1, (28.0 - 4.0 * (i / 2)) * (1.0 - smoothstep(0.55, 1.0, u)), 1.0, 0.7, 0.8, 0.0, -side)
	for i in 10:
		var side := 1.0 if i % 2 else -1.0
		veil.falling_star(moon + Vector2(side * (26 + 11 * i), 20), Vector2(side * 24, 300 + 24 * (i % 3)),
			(t - 0.05 * ((i * 3) % 10)) / 0.62, 12.0 + 4.0 * (i % 3), i)
