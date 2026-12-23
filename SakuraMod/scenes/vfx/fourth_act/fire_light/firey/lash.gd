extends Node2D
# One strike of her breath on a target: the stream itself splits round them (the rig draws that), this is what
# the blow knocks out of it. Origin: the middle of the target; her breath comes from the right.

const Flame := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/flame.gd")
const DECK := 135.0
const FALL := 1500.0

# Which strike of the breath this is, from 0. The rig tells.
var strike := 0
var age := 0.0
var fire := Flame.new()


func _ready():
	add_child(fire)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	var k := minf(0.62 + 0.10 * strike, 1.15)
	var salt := strike * 13
	fire.wipe()
	for i in mini(4 + strike, 9):
		var n := salt + i
		var u := (age - 0.02 * Flame.chance(n, 1.0)) / lerpf(0.26, 0.42, Flame.chance(n, 2.0))
		if u <= 0.0 or u >= 1.0:
			continue
		# On past them, up and down, never back at her.
		var out := Vector2.LEFT.rotated(lerpf(-1.35, 1.75, (i + Flame.chance(n, 3.0)) / mini(4 + strike, 9)))
		var at := out * lerpf(95.0, 260.0, 1.0 - pow(1.0 - u, 2.5)) * k + Vector2(0, -60.0 * u * u)
		var size := lerpf(80.0, 135.0, Flame.chance(n, 4.0)) * k * sin(PI * pow(u, 0.45))
		fire.tongue(at, out.lerp(Vector2.UP, 0.5 * u).normalized(), size, size * 0.24, 0.7 if out.y < 0.0 else -0.7, age * 13.0 + n, false)
	fire.burn()
	for i in mini(4 + 2 * strike, 14):
		var n := salt + i + 40
		var speed := Vector2(lerpf(-620.0, 160.0, Flame.chance(n, 5.0)), lerpf(-560.0, -90.0, Flame.chance(n, 6.0))) * lerpf(k, 1.0, 0.5)
		var floor_ := DECK + lerpf(-14.0, 40.0, Flame.chance(n, 7.0))
		var landing := (-speed.y + sqrt(speed.y * speed.y + 2.0 * FALL * floor_)) / FALL
		var size := lerpf(18.0, 32.0, Flame.chance(n, 8.0))
		if age < landing:
			var at := speed * age + Vector2(0, 0.5 * FALL * age * age)
			fire.fleck(at, -(speed + Vector2(0, FALL * age)).normalized(), size * smoothstep(50.0, 120.0, at.length()), age * 9.0 + n)
		else:
			var left := maxf(1.0 - (age - landing) / 0.3, 0.0)
			fire.tongue(Vector2(speed.x * landing, floor_), Flame.up(0.1), size * 1.3 * sqrt(left), size * 0.26 * sqrt(left), 0.6 if i % 2 else -0.6, age * 11.0 + n, false)
	fire.burn()
	fire.done()
