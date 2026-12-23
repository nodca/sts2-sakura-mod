extends Node2D
# Dark's Envelop. Origin: the middle of a target. The chain the rig laid round it slackly is pulled
# tight, her moon and star lock it, and then it goes out link by link: the bond stays, unseen.

const Chain := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/chain.gd")
const PULL := 0.09
const SNAP := 0.24
const LET_GO := 0.72
const GONE := 1.25
const CHEST := Vector2(4, -72)

var age := 0.0
var chain := Chain.new()


func _ready():
	add_child(chain)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	chain.wipe()
	var k := clampf(age / PULL, 0.0, 1.0)
	# It bites a little too deep, then holds.
	var slack := 1.0 - k * k if k < 1.0 else -0.22 * exp(-14.0 * (age - PULL)) * cos(34.0 * (age - PULL))
	var path := Chain.coil(Vector2.ZERO, slack)
	var gone := inverse_lerp(LET_GO, GONE, age)
	if gone < 1.0:
		chain.lay(path, Chain.length(path), maxf(gone, 0.0))
	chain.scatter(Vector2(0, -20), age - PULL, 14, 100.0, 120.0, 20.0, 0.5, 31)
	var shut := smoothstep(PULL, SNAP, age)
	var size := 33.0 * smoothstep(PULL * 0.5, PULL * 1.6, age) * (1.0 + 0.28 * exp(-16.0 * maxf(age - SNAP, 0.0)) * smoothstep(SNAP - 0.03, SNAP, age))
	chain.lock(CHEST, size * (1.0 - smoothstep(GONE - 0.22, GONE, age)), shut)
	chain.star(CHEST, 120.0 * sin(PI * clampf((age - SNAP) / 0.22, 0.0, 1.0)), 0.0)
	chain.star(CHEST, 60.0 * sin(PI * clampf((age - GONE + 0.12) / 0.26, 0.0, 1.0)), 0.6)
	chain.done()
