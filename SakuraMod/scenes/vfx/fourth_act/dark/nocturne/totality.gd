extends Node2D
# Dark's Eternal Night. Origin: the middle of a target. The shadow the rig sent has closed over it:
# at the blow the night turns over once, the corona leaps out, and then the first light comes back
# past the rim and the shadow slides off.

const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/umbra.gd")
const Night := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/night.gd")
const BURN := 0.075
const DAWN := 0.46
const GONE := 0.92

# The moon in the sky, in global coordinates; its light comes back from there.
var source := Vector2.INF
var clock := 0.0
var age := 0.0
var umbra := Umbra.new()
var sparks := Night.new()


func _ready():
	add_child(umbra)
	add_child(sparks)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	sparks.wipe()
	var way := Umbra.OVER.direction_to(to_local(source)) if source.is_finite() else Vector2(0.76, -0.65)
	var leap := 1.0 - pow(1.0 - clampf(age / 0.11, 0.0, 1.0), 3.0)
	var out := smoothstep(DAWN, GONE, age)
	var radius := Umbra.RADIUS * (1.0 + 0.07 * leap * exp(-9.0 * age))
	umbra.fall(Umbra.OVER, radius, lerpf(Umbra.AJAR, 0.78, leap) * (1.0 - 0.75 * out), clock + age,
			1.0 - smoothstep(GONE - 0.14, GONE, age))
	umbra.tell("burn", 1.0 if age < BURN else 0.0)
	umbra.tell("bead_at", way)
	umbra.tell("bead", smoothstep(DAWN - 0.10, DAWN, age) * (1.0 - smoothstep(DAWN + 0.12, GONE - 0.05, age)))
	umbra.tell("slip", 2.1 * out * out)
	sparks.scatter(Umbra.OVER, age, 26, Umbra.RADIUS, 190.0, 21.0, 0.85, 3)
	sparks.scatter(Umbra.OVER, age - DAWN, 22, Umbra.RADIUS * 0.7, 120.0, 17.0, 0.75, 11)
	sparks.done()
