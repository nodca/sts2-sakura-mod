extends Node2D
# Light's Judgment. Origin: the floor under a target. The rig's shafts have come down out of the
# sun, one for each card in the hand; here they slam shut into one beam that lights the target
# through, and the sun is stamped on the floor.

const Sol := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/sol.gd")
const Corona := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/corona.gd")
const Shafts := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/shafts.gd")
const SHUT := 0.07
const HELD := 0.42
const GONE := 0.64

var cards := 5
# The sun the light comes from, in global coordinates.
var source := Vector2.INF
var age := 0.0
var stamp := Corona.new()
var shafts := Shafts.new()
var sparks := Sol.new()


func _ready():
	stamp.lay()
	for each in [stamp, shafts, sparks]:
		add_child(each)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	for each in [shafts, sparks]:
		each.wipe()
	var high := to_local(source) if source.is_finite() else Vector2(600, -600)
	var weight := Sol.breadth(cards)
	var shut := clampf(age / SHUT, 0.0, 1.0)
	var out := smoothstep(HELD, GONE, age)

	# The sun on the floor: it springs open under the beam and goes by drawing its corona in.
	var grown := (1.0 - pow(1.0 - clampf((age - 0.03) / 0.13, 0.0, 1.0), 3.0)) * (1.0 - smoothstep(HELD + 0.06, HELD + 0.42, age))
	var size := weight * 1.25 + 40.0
	shafts.pool(Vector2.ZERO, size * 1.45 * grown, Sol.SLANT, 1.0)
	stamp.blaze(Vector2.ZERO, size, grown, age + 20.0, 0.8 * grown, Sol.SLANT)

	if shut < 1.0:
		for i in cards:
			var open := Sol.HELD_OPEN * (1.0 - shut * shut)
			var foot := Sol.foot(i, cards, open) + Sol.BEHIND * (1.0 - open)
			shafts.shaft(Sol.rise(high, foot), foot, 7.0, Sol.SLIT * (1.0 + shut), 0.85)
	if shut > 0.4 and out < 1.0:
		var swell := 1.0 + 0.22 * exp(-14.0 * maxf(age - SHUT, 0.0)) + 0.025 * sin(age * 60.0)
		var wide := weight * swell * (1.0 - out) * smoothstep(0.4, 1.0, shut)
		shafts.shaft(Sol.rise(high, Sol.BEHIND), Sol.BEHIND, wide * 0.72, wide, 1.0)

	var t := age - SHUT * 0.6
	sparks.motes(Vector2(0, -40), t, 12 + 3 * cards, Vector2(weight * 1.5, 26), 330.0, 22.0, 1.05, 3)
	sparks.motes(Vector2(0, -230), t, 10 + cards, Vector2(weight * 1.7, 150), 90.0, 17.0, 0.75, 9)
	for each in [shafts, sparks]:
		each.done()
