extends Node2D
# The top card of a player's discard pile goes under Earthy's Landslide. Origin: the floor
# under that player. Spawned only when a card really was buried.

const Geode := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd")
const CARD := Vector2(62, 88)
const HANG := Vector2(0, -330)
const FACE := Color(0.30, 0.13, 0.11)
const SHOWN := 0.14
const SINKS := 0.30
const UNDER := 0.62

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
	var grown := smoothstep(0.0, SHOWN, age)
	var sink := smoothstep(SINKS, UNDER, age)
	var heat := smoothstep(0.05, 0.25, age) * (1.0 - smoothstep(UNDER, UNDER + 0.22, age))
	var floor_y := 14.0
	for side in [-1.0, 1.0]:
		geode.rift(Geode.crooked(Vector2(0, floor_y), Vector2(side * 150.0, floor_y), 70 + int(side), 5.0, 30.0), 1.0, 20.0, heat, 3, 0.0)
	var middle := HANG.lerp(Vector2(0, floor_y + CARD.y + 6.0), sink * sink)
	var lean := 0.10 * (1.0 - sink)
	card(middle, lean, grown, floor_y)
	geode.flare(middle + Vector2(-34, -60), 70.0 * sin(PI * clampf((age - 0.04) / 0.22, 0.0, 1.0)), 0.3)
	geode.flakes(HANG, age - 0.02, 10, 150.0, 10.0, 0.7, 4)
	# The floor closes on it.
	geode.rubble(Vector2(0, floor_y), age - UNDER + 0.06, 12, 340.0, 12.0, 0.55, 31, Vector2(80, 6), 2)
	geode.done()


# A gilt card, only as much of it as is above the floor.
func card(at: Vector2, lean: float, size: float, floor_y: float):
	if size < 0.1:
		return
	for plate in [[1.10, Geode.RIM], [1.04, Geode.GOLD], [0.90, FACE], [0.80, Geode.EMBER], [0.765, FACE]]:
		var half: Vector2 = CARD * size - CARD * Vector2(1.0, 0.70) * (1.0 - plate[0]) * size
		above(at, lean, [Vector2(-half.x, -half.y), Vector2(half.x, -half.y), half, Vector2(-half.x, half.y)], plate[1], floor_y)
	for turn in 2:
		var points := PackedVector2Array()
		for i in 8:
			points.append(Vector2.from_angle(i * PI * 0.25 + turn * PI * 0.25) * (38.0 if i % 2 == 0 else 11.0) * size * (1.0 if turn == 0 else 0.62))
		for i in 8:
			above(at, lean, [Vector2.ZERO, points[i], points[(i + 1) % 8]], Geode.GOLD if (i + turn) % 2 else Geode.GLOW, floor_y)


func above(at: Vector2, lean: float, corners: PackedVector2Array, color: Color, floor_y: float):
	var kept := PackedVector2Array()
	for i in corners.size():
		var a := at + corners[i].rotated(lean)
		var b := at + corners[(i + 1) % corners.size()].rotated(lean)
		if a.y <= floor_y:
			kept.append(a)
		if (a.y <= floor_y) != (b.y <= floor_y):
			kept.append(a.lerp(b, (floor_y - a.y) / (b.y - a.y)))
	for i in range(1, kept.size() - 1):
		geode.face([kept[0], kept[i], kept[i + 1]], [color, color, color])
