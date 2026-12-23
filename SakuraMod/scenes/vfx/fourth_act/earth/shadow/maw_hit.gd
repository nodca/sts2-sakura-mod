extends Node2D
# Shadow's bite. Origin: the floor under the target. The rig has raised the open maw out of the
# dark there; it shuts here, holds what it caught and falls apart.

const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/shadow/umbra.gd")
const LENGTH := 600.0
# How far each half leans out while it waits.
const GAPE := 0.27
const SNAP := 0.06
const HELD := 0.30
const CHEST := Vector2(0, -290)

var age := 0.0
var dark := Umbra.new()


func _ready():
	add_child(dark)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	dark.wipe()
	var shut := pow(clampf((age + 0.012) / SNAP, 0.0, 1.0), 1.6)
	# It springs back a little and bites down again.
	var open := lerpf(GAPE, 0.0, shut) + 0.085 * sin(PI * clampf((age - SNAP) / 0.10, 0.0, 1.0))
	var gone := smoothstep(HELD, HELD + 0.22, age)
	for side in [-1.0, 1.0]:
		dark.jaw(side, LENGTH, open, 1.0 - 0.55 * gone, 1.0 - gone)
	dark.burst(CHEST, age - SNAP * 0.8, 430.0, 10, 0.20, 2, 0.45)
	dark.scraps(CHEST, age - SNAP, 10, 420.0, 34.0, -PI * 1.15, PI * 0.15, 0.6, 5)
	for i in 4:
		dark.scraps(Vector2(0, -110.0 - 125.0 * i), age - HELD + 0.02 - 0.02 * i, 4, 170.0, 32.0, -PI * 1.1, PI * 0.1, 0.6, 20 + 9 * i)
	dark.done()
