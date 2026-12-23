extends Node2D
# Wood's strike. Origin: the floor under the target. The rig has wound loose roots round its
# legs; as her fist closes they climb, draw tight, hold, and go back under.

const Grove := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/wood/grove.gd")
# How many roots there are, how high they reach and how thick they are, by the strength of the grip.
const COUNT := [2, 3, 4]
const HEIGHT := [290.0, 380.0, 470.0]
const THICK := [17.0, 19.0, 21.0]
# How far up, of that, they wait before the hit.
const LOOSE := 0.50
const CINCH := 0.08
const HELD := 0.52

# How much of the player's deck feeds the roots: 0, 1 or 2.
var tier := 0
var age := 0.0
var grove := Grove.new()


func _ready():
	add_child(grove)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	grove.wipe()
	var shut := pow(clampf((age + 0.016) / CINCH, 0.0, 1.0), 1.5)
	var gone := smoothstep(HELD, HELD + 0.34, age)
	# They give a little and bite down again.
	var tight := shut - 0.22 * sin(PI * clampf((age - CINCH) / 0.13, 0.0, 1.0))
	var head := lerpf(LOOSE, 1.0, shut) * (1.0 - gone)
	grove.snare(COUNT[tier], head, tight, HEIGHT[tier], THICK[tier], smoothstep(0.02, 0.16, age), 1.0 - 0.6 * gone)
	var heart := Vector2(0, -HEIGHT[tier] * 0.55)
	grove.clods(Vector2(0, 6), age, 9 + 4 * tier, 640.0, 15.0, 150.0, 3)
	grove.flurry(heart, age - 0.03, 9 + 5 * tier, 250.0 + 40.0 * tier, 44.0, 1.0, 7, Vector2(70, 90))
	grove.done()
