extends Node2D
# One stone of Earthy's Rockfall. Origin: the middle of the target. The rig has carried the
# stone over its head to `OVER`; here it comes down and breaks on it.

const Geode := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/earthy/geode.gd")
# For the right hand's stone; the left hand's comes from the other side.
const OVER := Vector2(64, -400)
const CROWN := Vector2(8, -120)
const SIZE := 74.0
const FALL := 0.05
# The floor, from the middle of the target.
const FLOOR := 236.0

var hit := 0
var age := 0.0
var geode := Geode.new()


func _ready():
	add_child(geode)
	paint()


func _process(delta: float):
	age += delta
	paint()


static func over(index: int) -> Vector2:
	return OVER * Vector2(-1.0 if index % 2 else 1.0, 1.0)


func paint():
	geode.wipe()
	var from := over(hit)
	var crown := CROWN * Vector2(-1.0 if hit % 2 else 1.0, 1.0)
	var k := pow(clampf((age + 0.012) / FALL, 0.0, 1.0), 1.4)
	if k < 1.0:
		var at := from.lerp(crown, k)
		for i in 5:
			var off := Vector2((i - 2) * 24.0, 12.0 * absf(i - 2))
			geode.ribbon([at + off, at + off + (from - crown) * (0.45 + 0.2 * Geode.chance(i, 1.0)) * minf(k + 0.4, 1.0)], 7.0, Geode.GOLD)
		geode.gem(at, SIZE, Vector3(1.0 + hit, 2.0, age * 9.0), 31 + hit)
	var t := age - FALL
	if t > 0.0:
		geode.rays(crown, t, 330.0, 11, 0.20, hit)
		geode.flare(crown, 190.0 * (1.0 - smoothstep(0.0, 0.17, t)) * smoothstep(-0.02, 0.02, t), 0.12 - 0.3 * hit)
		# The stone comes apart: its own pieces first, then splinters.
		for i in 7:
			var way := Vector2.from_angle(i * TAU / 7.0 + 0.4 + hit)
			var flight := Geode.thrown(crown + way * SIZE * 0.42, way * Vector2(860, 620) * (0.40 + 0.75 * Geode.chance(i, hit + 1.0)), t, FLOOR + 24.0 * Geode.chance(i, 8.0))
			var fell := flight.z
			geode.gem(Vector2(flight.x, flight.y), (12.0 + 24.0 * Geode.chance(i, hit + 3.0)) * (1.0 - smoothstep(0.45, 0.80, t)), Vector3(i + fell * 8.0, i * 1.7 + fell * 6.0, fell * 5.0), 40 + i)
		geode.rubble(crown, t, 14, 620.0, 13.0, 0.8, 9 + hit, Vector2(50, 40), 0, FLOOR)
		geode.flakes(crown, t, 12, 230.0, 12.0, 0.8, 3 + hit)
	geode.done()
