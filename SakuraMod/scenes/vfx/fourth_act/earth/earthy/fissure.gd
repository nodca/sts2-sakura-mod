extends Node2D
# Earthy's Tremor. Origin: the floor under the target. The rig's rift has just reached it: the
# floor gives way and crystal stands up through it.

const Geode := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd")
# By how much Sediment the player left: how many crystals, how high, how wide.
const COUNT := [5, 8, 11]
const HEIGHT := [170.0, 235.0, 310.0]
const REACH := [135.0, 180.0, 225.0]
const WIDTH := [9.0, 12.0, 16.0]
const HELD := 0.50

var tier := 0
var age := 0.0
var geode := Geode.new()


func _ready():
	add_child(geode)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	geode.wipe()
	var reach: float = REACH[tier]
	var heat := 1.0 - smoothstep(HELD, HELD + 0.55, age)
	var open := smoothstep(-0.03, 0.08, age)
	for i in 4 + tier:
		var way := Vector2.from_angle(0.25 + i * TAU / (4 + tier)) * Vector2(1.0, 0.26)
		geode.rift(Geode.crooked(Vector2.ZERO, way * reach * 1.45, i + 20, 9.0, 34.0), open, WIDTH[tier], heat, i, 0.7)
	var count: int = COUNT[tier]
	for row in 2:
		for i in range(row, count, 2):
			var s := i / (count - 1.0) * 2.0 - 1.0
			# High at the sides, low before the body, so whoever is struck stays in sight.
			var tall := lerpf(0.42, 1.0, smoothstep(0.15, 0.7, absf(s))) * (1.0 - 0.32 * absf(s)) * (0.85 + 0.3 * Geode.chance(i, 2.0))
			var up := Geode.risen(age + 0.03, 0.045 * absf(s), HELD + 0.05 * Geode.chance(i, 4.0))
			geode.crystal(Vector2(s * reach, -10.0 + 22.0 * row), s * 0.42 + 0.12 * (Geode.chance(i, 5.0) - 0.5), HEIGHT[tier] * tall * up, (17.0 + 4.0 * tier) * (0.8 + 0.5 * tall), i + 3, heat)
	geode.rays(Vector2(0, -20), age, reach * 2.0, 10, 0.18, 4, 0.55)
	geode.rubble(Vector2(0, -20), age, 10 + 6 * tier, 620.0 + 90.0 * tier, 15.0, 0.85, 5, Vector2(reach * 0.8, 10), 2 + tier)
	geode.flakes(Vector2(0, -130), age - 0.03, 8 + 4 * tier, reach * 1.3, 11.0, 0.9, 8)
	geode.done()
