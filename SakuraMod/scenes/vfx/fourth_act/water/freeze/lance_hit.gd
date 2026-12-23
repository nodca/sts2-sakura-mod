extends Node2D
# Where one of Freeze's four lances lands. Origin: the floor under the target. The first three
# stay planted round the target; the last is the largest and breaks them all with it.

const Crystal := preload("res://SakuraMod/scenes/vfx/fourth_act/water/freeze/crystal.gd")
# Where each stands on the floor: x, lean, length, half width. The last strikes the body.
const PLANTS := [
	Vector4(-104, 0.56, 420, 25), Vector4(70, 0.30, 350, 23), Vector4(-26, 0.86, 430, 26), Vector4(-6, 0.80, 520, 43)
]
const LAST := 3
const CHEST := Vector2(-4, -290)
const STANDING := &"freeze_lances"
# How far up its shaft each of the three meets the body.
const WOUND := [240.0, 255.0, 200.0]
# How much of a lance goes into the floor, and how long it may stand if no last one comes.
const BURIED := 60.0
const PATIENCE := 1.5

var hit := 0
var age := 0.0
var broken := -1.0
var struck := false
var ice := Crystal.new()


func _ready():
	add_child(ice)
	if hit == LAST:
		broken = 0.05
	else:
		add_to_group(STANDING)
	paint()


func _process(delta: float):
	age += delta
	if broken < 0.0 and age > PATIENCE:
		broken = age
	if hit == LAST and age >= broken and not struck:
		struck = true
		for other in get_tree().get_nodes_in_group(STANDING):
			if other.broken < 0.0 and other.global_position.distance_to(global_position) < 40.0:
				other.broken = other.age
	paint()


func paint():
	ice.wipe()
	if hit == LAST:
		finale()
	else:
		plant()
	ice.done()


func plant():
	var it: Vector4 = PLANTS[hit]
	var foot := Vector2(it.x, 0)
	var lean := it.y + 0.07 * sin(age * 75.0) * exp(-age * 13.0)
	var gone := age - broken if broken >= 0.0 else -1.0
	ice.fade = 1.0 - smoothstep(0.25, 0.7, gone)
	ice.hoar(foot, 105.0, smoothstep(0.0, 0.16, age), 8, hit)
	ice.fade = 1.0
	if gone < 0.0:
		ice.flash = 0.7 * (1.0 - smoothstep(0.02, 0.12, age))
		ice.prism(foot, lean, it.z, it.w)
		ice.flash = 0.0
		# Splinters driven up out of the floor round it.
		for i in 4:
			var side := -1.0 if i % 2 else 1.0
			var rise := smoothstep(0.0, 0.07 + 0.02 * i, age)
			ice.prism(foot + Vector2(side * (24 + 13 * i), 5 + 2 * i), side * (0.45 + 0.12 * i), (74 - 11 * i) * rise, 11.0 - i)
	else:
		for i in 6:
			var at := foot + Crystal.up(it.y) * it.z * (0.10 + 0.16 * i)
			ice.debris(at, gone, 3, 210.0, 27.0 - 2.0 * i, -PI * 0.95, -PI * 0.05, 8.0, 0.7, hit * 20 + i * 3)
	# The blow itself, where the shaft crosses the body.
	var wound: Vector2 = foot + Crystal.up(it.y) * WOUND[hit]
	ice.gleam(wound, 120.0 * sin(PI * clampf(age / 0.16, 0.0, 1.0)), it.y)
	ice.debris(wound, age, 7, 230.0, 21.0, PI * 0.72, PI * 1.55, 8.0, 0.55, hit * 7)


func finale():
	var it: Vector4 = PLANTS[LAST]
	var t := age - broken
	if t < 0.0:
		ice.flash = 0.35
		ice.lance(CHEST - Crystal.up(it.y) * BURIED, -Crystal.up(it.y), it.z, it.w)
		return
	ice.fade = 1.0 - smoothstep(0.45, 0.85, t)
	ice.hoar(Vector2.ZERO, 235.0, 1.0 - pow(1.0 - clampf(t / 0.2, 0.0, 1.0), 2.0), 13, 5)
	# A flower of ice stands for a moment where it struck, then flies apart too.
	var open := 1.0 - pow(1.0 - clampf(t / 0.09, 0.0, 1.0), 3.0)
	ice.fade = 1.0
	if t < 0.2:
		ice.flash = 0.75 * (1.0 - smoothstep(0.0, 0.1, t))
		for i in 11:
			var k := (i * 4) % 11
			var way := Vector2.from_angle(k * TAU / 11.0 + 0.2)
			var far := (150.0 + 105.0 * absf(sin(k * 2.1 + 0.6))) * open
			ice.lance(CHEST + way * far, way, far * 0.96, 13.0 + 6.0 * (k % 3))
		ice.flash = 0.0
	ice.gleam(CHEST, 250.0 * sin(PI * clampf(t / 0.22, 0.0, 1.0)), 0.3)
	ice.debris(CHEST, t - 0.10, 26, 520.0, 40.0, -PI * 1.18, PI * 0.18, 10.0, 0.95, 40)
	ice.debris(CHEST, t - 0.02, 16, 330.0, 19.0, 0.0, TAU, 10.0, 0.7, 90)
