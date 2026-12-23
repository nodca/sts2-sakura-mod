extends Node2D
# One of Shadow's three rakes. Origin: the floor under the target. The rig has already put the
# talons out of the dark there; this takes over as they tear upward: from one side, from the
# other, then both at once.

const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/umbra.gd")
const LAST := 2
const RISE := 0.10
const CHEST := Vector2(0, -290)

var hit := 0
var age := 0.0
var dark := Umbra.new()


# The sides the claws of a hit come from.
static func sides(index: int) -> Array:
	return [[1.0], [-1.0], [-1.0, 1.0]][mini(index, LAST)]


func _ready():
	add_child(dark)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	dark.wipe()
	var both := hit >= LAST
	var size := 1.18 if both else 1.0
	# The last pair locks for a moment before it lets go.
	var held := 0.20 if both else 0.09
	var u := 1.0 - pow(1.0 - clampf((age + 0.012) / RISE, 0.0, 1.0), 2.2)
	var left := 1.0 - smoothstep(held, held + 0.11, age)
	var tremble := 0.03 * sin(age * 95.0) * (1.0 if both and age > RISE and age < held else 0.0)
	for side: float in sides(hit):
		dark.claw(side, clampf(u + tremble, 0.0, 1.05), 1.0, left, size)
	for side: float in sides(hit):
		var trail := smoothstep(held + 0.08, held + 0.34, age)
		dark.cuts(side, trail * 0.8, smoothstep(0.0, RISE, age + 0.02), (17.0 if both else 14.0) * (1.0 - smoothstep(held + 0.12, held + 0.36, age)), 3 if both else Umbra.TALONS)
	var sweep: float = -PI * 0.5 if both else -PI * 0.5 - sides(hit)[0] * 0.7
	dark.scraps(CHEST, age - 0.04, 12 if both else 6, 330.0 if both else 240.0, 30.0 if both else 24.0,
		sweep - (2.6 if both else 1.1), sweep + (2.6 if both else 1.1), 0.62, hit * 11)
	for side: float in sides(hit):
		dark.scraps(Vector2(side * 170.0, -170), age - held, 6, 120.0, 26.0, -PI, 0.0, 0.5, 40 + hit * 7)
	dark.done()
