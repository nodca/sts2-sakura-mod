extends Node2D
# Light's Benediction. Origin: the floor under a target. The cloud the rig sent over it parts and
# the sun comes through in shafts; then the cloud closes and thins away.

const Nimbus := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/nimbus.gd")
const Shafts := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/shafts.gd")
const Sol := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/sol.gd")
const FALL := 0.07
const HELD := 0.50
const GONE := 0.86

# The sun behind the cloud, in global coordinates, and the clock the cloud drifts by.
var source := Vector2.INF
var drift := 0.0
var age := 0.0
var cloud := Nimbus.new()
var shafts := Shafts.new()
var sparks := Sol.new()


func _ready():
	for each in [shafts, cloud, sparks]:
		add_child(each)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	for each in [shafts, sparks]:
		each.wipe()
	var out := smoothstep(HELD, GONE, age)
	var sunward := Sol.OVER.direction_to(to_local(source)) if source.is_finite() else Vector2(0.5, -0.8)
	var part := lerpf(Sol.AJAR, 1.0, clampf(age / 0.10, 0.0, 1.0)) * (1.0 - out)
	cloud.hang(Sol.OVER, Sol.CLOUD, 1.0 - 0.75 * smoothstep(HELD + 0.12, 1.25, age), part, drift + age, sunward, 1.0 - smoothstep(0.85, 1.25, age))
	shafts.pool(Vector2(-20, 0), 190.0, Sol.SLANT, 0.85 * smoothstep(0.03, 0.10, age) * (1.0 - out))
	shafts.through(Sol.OVER, Vector2.ZERO, clampf(age / FALL, 0.0, 1.0), 0.95 * (1.0 - out), age)
	sparks.motes(Vector2(-10, -150), age - 0.05, 22, Vector2(130, 150), 120.0, 17.0, 1.0, 11)
	for each in [shafts, sparks]:
		each.done()
