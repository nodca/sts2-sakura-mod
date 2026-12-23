extends Node2D
# Arson, where it lands: her feathers stand in the deck, fire leaps up round the target, then burns low where
# each feather sticks until there is nothing left of it. Origin: the target's feet.

const Flame := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/flame.gd")
const LONG := Flame.LONG
const OUT := 1.75

var age := 0.0
var fire := Flame.new()


func _ready():
	add_child(fire)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	fire.wipe()
	if age < OUT:
		for i in 3:
			var way := Vector2.from_angle(Flame.LEANS[i])
			var burnt := 0.85 * smoothstep(0.1, 1.05, age)
			fire.feather(Flame.PLANTS[i], way, LONG, burnt)
			fire.blaze(Flame.feather_end(Flame.PLANTS[i], way, LONG, burnt), Flame.up(0.25), 92.0 * (1.0 - burnt) + 20.0, 24.0, i + 11, age * 12.0)
		leap()
		for i in 3:
			hearth(Flame.PLANTS[i], i)
		fire.burn()
	fire.done()


# The first flare. It stands beside her more than before her, so the hit stays readable.
func leap():
	for i in 4:
		var k := (age - 0.04 * i) / lerpf(0.42, 0.55, Flame.chance(i, 2.0))
		if k <= 0.0 or k >= 1.0:
			continue
		var x: float = [-1.0, 1.0, -0.42, 0.5][i]
		var rise := sin(PI * pow(k, 0.5))
		fire.blaze(Vector2(x * 112.0, 8.0 + 14.0 * (1.0 - absf(x))), Flame.up(x * 0.16), [310.0, 270.0, 150.0, 130.0][i] * rise, 62.0 * (1.0 - 0.45 * k), i, age * 13.0)


func hearth(at: Vector2, which: int):
	var size := smoothstep(0.0, 0.10, age) * (1.0 - smoothstep(1.05, OUT - 0.08, age))
	fire.blaze(at + Vector2(-6, 6), Flame.up(0.10 * sin(age * 5.0 + which)), [118.0, 92.0, 126.0][which] * size, 42.0 * sqrt(size), which + 7, age * 11.0)
	# Drops that tear off and go out on their way up.
	for i in 3:
		var n := which * 3 + i
		var k := fmod(age * lerpf(1.3, 1.9, Flame.chance(n, 5.0)) + Flame.chance(n, 6.0), 1.0)
		var p := at + Vector2((Flame.chance(n, 7.0) - 0.5) * 66.0 + 12.0 * sin(k * 7.0 + n), -62.0 - 125.0 * k)
		fire.fleck(p, Flame.up(0.4 * sin(k * 7.0 + n)), 25.0 * (1.0 - k) * size, age * 9.0 + n)
