extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Light's sunlight on the floor and in the air, in flat gold. The rig and the impact scene share it
# and the fan of shafts below; the suns themselves are corona.gd's.

const PALE := Color(1.0, 0.98, 0.86)
const GOLD := Color(1.0, 0.84, 0.40)
const AMBER := Color(0.94, 0.57, 0.19)
const EDGE := Color(0.50, 0.20, 0.13)
# One shaft for every card in the hand, and one for an empty hand.
const MOST := 10
# How far the fan still stands open when the blow lands; the impact scene shuts it from there.
const HELD_OPEN := 0.42
# Half the width of a single shaft on the floor.
const SLIT := 21.0
# The beam goes through the target and comes down behind it, this far from its feet.
const BEHIND := Vector2(-255, 2)
# The radius of the sun in the painting: light leaves it from its edge.
const DISC := 132.0
# Benediction's cloud: where it hangs over someone's feet, half its width, and how far it has
# parted when the light comes through.
const OVER := Vector2(20, -690)
const CLOUD := 235.0
const AJAR := 0.25


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


# Where shaft `i` of `count` meets the floor, from the feet it closes in on.
static func foot(i: int, count: int, open: float) -> Vector2:
	var s := (i + 0.5) / count * 2.0 - 1.0
	return Vector2(s * minf(70.0 + 26.0 * count, 310.0), 22.0 * cos(s * PI * 0.5) * (1.0 if i % 2 else -0.7)) * open


# Where the light that falls on `to` leaves the sun at `high`.
static func rise(high: Vector2, to: Vector2) -> Vector2:
	return high + high.direction_to(to) * DISC


# Half the width of the one beam they all become.
static func breadth(count: int) -> float:
	return 46.0 + 7.5 * count


# The end of a shaft on the floor, in the shape of a card, lying the way the light falls.
func pane(at: Vector2, half: float, slope: float, grown: float):
	if grown <= 0.02:
		return
	for pass_ in 3:
		var w: float = half * [1.16, 1.0, 0.68][pass_] * grown
		var h: float = half * SLANT * [2.5, 2.25, 1.6][pass_] * grown
		var lean := Vector2(-slope, 1.0) * h
		var color: Color = [EDGE, GOLD, PALE][pass_]
		var across := Vector2(w, 0)
		face([at - across - lean, at + across - lean, at + across + lean, at - across + lean], [color, color, color, color])


# Splinters of light that rise and wink out by shrinking.
func motes(at: Vector2, t: float, count: int, spread: Vector2, rise: float, size: float, life: float, seed := 0):
	if t <= 0.0:
		return
	for i in count:
		var own := life * (0.6 + 0.4 * chance(i, seed + 3.0))
		if t >= own:
			continue
		var k := t / own
		var from := Vector2(chance(i, seed + 1.0) * 2.0 - 1.0, chance(i, seed + 2.0) * 2.0 - 1.0) * spread
		var p := at + from * (1.0 + 0.5 * k) - Vector2(0, rise * (0.4 + 0.8 * chance(i, seed + 4.0)) * (1.0 - pow(1.0 - k, 2.0)))
		var big := size * (0.5 + 0.7 * chance(i, seed + 5.0)) * sin(PI * pow(k, 0.45))
		var wide := big * 0.34 * absf(cos(t * 9.0 + i * 1.9))
		face([p + Vector2(0, -big), p + Vector2(maxf(wide, 1.0), 0), p + Vector2(0, big)], [PALE, GOLD, GOLD])
		face([p + Vector2(0, -big), p - Vector2(maxf(wide, 1.0), 0), p + Vector2(0, big)], [GOLD, AMBER, AMBER])


# Springs to full size within a few frames.
static func up_to(frames: float) -> float:
	var k := clampf(frames / 2.0, 0.0, 1.0)
	return 1.0 + 2.4 * pow(k - 1.0, 3.0) + 1.4 * pow(k - 1.0, 2.0)
