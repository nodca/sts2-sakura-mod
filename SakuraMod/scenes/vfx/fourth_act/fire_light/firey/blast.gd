extends Node2D
# The fireball breaking on its target. It opens like a flower, hollow at once so the target stays in sight, and
# throws burning drops about the deck. Origin: the middle of the target.

const Flame := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/flame.gd")
const DECK := 135.0
const FALL := 1500.0

# 0, 1, 2: the more Burns went into the ball.
@export_range(0, 2) var tier := 0

var age := 0.0
var behind := Flame.new()
var fire := Flame.new()


func _ready():
	add_child(behind)
	add_child(fire)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	var k: float = [0.72, 0.95, 1.24][tier]
	fire.wipe()
	behind.wipe()
	flash(k)
	petals(k)
	if tier > 0:
		wave(k)
	fire.burn()
	drops(k)
	fire.done()
	behind.done()


# A flat star for two frames, no more.
func flash(k: float):
	if age > 0.09:
		return
	var open := 1.0 - 0.45 * age / 0.09
	for wash in [[1.0, Flame.ORANGE], [0.78, Flame.GOLD], [0.54, Flame.PAPER]]:
		var points := PackedVector2Array([Vector2.ZERO])
		var colors := PackedColorArray([wash[1]])
		var triangles := PackedInt32Array()
		for i in 28:
			var far: float = 190.0 * k * open * wash[0] * (0.52 if i % 2 else lerpf(0.8, 1.15, Flame.chance(i, 1.0)))
			points.append(Vector2.from_angle(TAU * i / 28.0 + 0.1) * far)
			colors.append(wash[1])
			triangles.append_array([0, i + 1, (i + 1) % 28 + 1])
		behind.solid(points, colors, triangles)


# At first one body that hides her; then it tears, and the lumps fly apart and up until they are gone.
func petals(k: float):
	var many: int = [7, 9, 12][tier]
	var life: float = [0.50, 0.60, 0.74][tier]
	for i in many:
		var u := (age - 0.03 * Flame.chance(i, 2.0)) / (life * lerpf(0.62, 1.0, Flame.chance(i, 3.0)))
		if u <= 0.0 or u >= 1.0:
			continue
		var out := Vector2.from_angle(TAU * (i + 0.8 * Flame.chance(i, 4.0)) / many)
		var reach := 1.0 - pow(1.0 - u, 3.0)
		var bulk := lerpf(0.62, 1.25, Flame.chance(i, 5.0)) * k
		var foot := out * lerpf(18.0, lerpf(120.0, 250.0, Flame.chance(i, 6.0)), reach) * k + Vector2(0, -95.0 * u * u * k)
		# They leave straight, then fire remembers that it rises.
		var way := out.rotated(0.3).lerp(Vector2.UP, 0.7 * u).normalized()
		var left := sin(PI * pow(u, 0.36))
		fire.ember(foot, 40.0 * bulk * pow(left, 1.5) * (1.0 - u))
		fire.blaze(foot - way * 12.0 * bulk, way, 175.0 * bulk * left, 58.0 * bulk * (1.0 - 0.6 * u), i, age * 12.0)


# The big ones also run out over the deck, to either side.
func wave(k: float):
	var u := (age - 0.05) / (0.60 if tier == 2 else 0.46)
	if u <= 0.0 or u >= 1.0:
		return
	var reach := 1.0 - pow(1.0 - u, 2.2)
	for i in 6:
		var side := -1.0 if i % 2 else 1.0
		var lag := i / 2
		var foot := Vector2(side * maxf(330.0 * reach - 66.0 * lag * sqrt(reach), 0.0) * k, DECK + 10.0 + 9.0 * lag)
		fire.blaze(foot, Flame.up(side * lerpf(0.75, 0.15, u)), lerpf(150.0, 80.0, lag / 2.0) * k * sin(PI * pow(u, 0.55)), 46.0 * k * (1.0 - 0.6 * u), i + 20, age * 12.0)


# They fly in an arc, land, and burn out where they lie.
func drops(k: float):
	for i in [9, 16, 26][tier]:
		var speed := Vector2(lerpf(-560.0, 560.0, Flame.chance(i, 7.0)), lerpf(-760.0, -170.0, Flame.chance(i, 8.0))) * lerpf(k, 1.0, 0.4)
		var floor_ := DECK + lerpf(-18.0, 46.0, Flame.chance(i, 9.0))
		var landing := (-speed.y + sqrt(speed.y * speed.y + 2.0 * FALL * floor_)) / FALL
		var size := lerpf(20.0, 42.0, Flame.chance(i, 10.0))
		if age < landing:
			var at := speed * age + Vector2(0, 0.5 * FALL * age * age)
			var way := -(speed + Vector2(0, FALL * age)).normalized()
			fire.fleck(at, way, size * smoothstep(70.0, 150.0, at.length()), age * 9.0 + i)
			continue
		var left := 1.0 - (age - landing) / lerpf(0.25, 0.6, Flame.chance(i, 11.0))
		if left > 0.0:
			var beat := 0.8 + 0.2 * sin(age * 15.0 + i * 2.0)
			fire.tongue(Vector2(speed.x * landing, floor_), Flame.up(0.15 * sin(age * 8.0 + i)), size * 1.35 * beat * sqrt(left), size * 0.26 * sqrt(left), 0.7 if i % 2 else -0.7, age * 11.0 + i, false)
	fire.burn()
