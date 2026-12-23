extends "window.gd"
# Flood: water wells up around her, runs over everyone as one low wave, and what she had stored
# rolls home and stands up around her as a curtain.

# Where it wells up, from the middle of her standee.
const HOME := -60.0
const TALL := 118.0
# It runs on this long after the blow before any of it turns back.
const HOLD := 0.30
# Then it is home, and the curtain has stood long enough.
const RETURN := 0.45
const CLOSE := 1.75

var floor_y := 0.0
var goal := 0.0
var share := 0.0
var swell := 0.0
var rush := 0.0
var busy := false
var called := false
# Seconds since the blow, and since the water turned back; -1 before.
var struck := -1.0
var drawn := -1.0
var rolls: Array[Vector4] = [Vector4.ZERO, Vector4.ZERO]


func _init():
	super()
	water.get_node("Dragon").hide()
	water.get_node("Flood").show()


# `points` are the players' places on the floor, `home` the height of hers.
func rise(points: Array[Vector2], home: float):
	var from := points[0]
	var to := points[0]
	goal = 0.0
	for p in points:
		from = from.min(p)
		to = to.max(p)
		goal += p.x / points.size()
	floor_y = (minf(from.y, home) + maxf(to.y, home)) * 0.5
	var reach := 330.0 + (maxf(to.y, home) - minf(from.y, home)) * 2.0
	shape.set_shader_parameter("ground", Vector2(-floor_y, reach))
	busy = true
	called = false
	struck = -1.0
	drawn = -1.0
	swell = 0.0
	rush = 0.0
	detail = 0.75
	open(Rect2(from.x - 560.0, floor_y - 470.0, 1010.0 - from.x, 640.0 + reach * 0.1))
	pose()


# `t` runs from 0 as she lifts the water to 1 at the blow.
func follow(t: float):
	swell = smoothstep(0.0, 0.55, t)
	rush = pow(clampf((t - 0.42) / 0.58, 0.0, 1.0), 1.5)


func strike():
	swell = 1.0
	rush = 1.0
	struck = 0.0


func gather(amount: float):
	share = amount
	called = true


func advance(delta: float):
	if not busy:
		return
	flow(delta)
	if struck >= 0.0:
		struck += delta
	if drawn >= 0.0:
		drawn += delta
	elif called and struck >= HOLD:
		drawn = 0.0
	if drawn > CLOSE or drawn < 0.0 and struck > 1.3:
		leave()
		return
	pose()


func leave():
	busy = false
	close()


func pose():
	var since := maxf(struck, 0.0)
	# Out: slow while it wells up, then a rush that runs on past them.
	var front := lerpf(HOME + 90.0, HOME - 110.0, swell)
	front = lerpf(front, goal + 60.0, rush) - 620.0 * (1.0 - exp(-3.0 * since))
	var tall := TALL * (0.45 * swell + 0.55 * rush) * (1.0 - 0.75 * smoothstep(0.15, 0.95, since))
	var tail := lerpf(HOME + 170.0, front + 260.0, smoothstep(0.05, 0.75, since))
	rolls[0] = Vector4(front, tall, -1.0, tail - front)
	var worn := Vector2(smoothstep(0.20, 1.0, since), 0.0)
	# Home again, as high as there is water for.
	rolls[1] = Vector4.ZERO
	var veil := Vector4.ZERO
	if drawn >= 0.0:
		var back := pow(clampf(drawn / RETURN, 0.0, 1.0), 1.35)
		var home := lerpf(goal - 60.0, HOME - 150.0, back)
		var full := lerpf(0.62, 1.05, share)
		rolls[1] = Vector4(home, TALL * full * smoothstep(0.0, 0.12, drawn) * (1.0 - smoothstep(RETURN, RETURN + 0.22, drawn)), 1.0, 420.0)
		worn.y = smoothstep(RETURN - 0.08, RETURN + 0.25, drawn)
		var up := smoothstep(RETURN - 0.10, RETURN + 0.22, drawn)
		var fall := smoothstep(CLOSE - 0.45, CLOSE, drawn)
		up += 0.10 * sin(PI * smoothstep(RETURN + 0.10, RETURN + 0.45, drawn))
		veil = Vector4(HOME + 40.0, lerpf(230.0, 440.0, share) * up * (1.0 - 0.7 * fall), 225.0, fall)
	# It breaks against the floor around her as it arrives.
	crown(0, Vector3(HOME + 20.0, floor_y - 10.0, 60), Vector3(-0.12, 1.0, 0.42), lerpf(210.0, 300.0, share), (drawn - RETURN + 0.04) / 0.62)
	material.set_shader_parameter("clarity", lerpf(0.56, 0.74, smoothstep(RETURN - 0.1, RETURN + 0.2, drawn)))
	shape.set_shader_parameter("rolls", rolls)
	shape.set_shader_parameter("worn", worn)
	shape.set_shader_parameter("veil", veil)
	var well := maxf(swell * (1.0 - smoothstep(0.2, 0.7, since)), smoothstep(RETURN - 0.1, RETURN + 0.1, drawn) * (1.0 - smoothstep(CLOSE - 0.4, CLOSE, drawn)))
	pool(0, Vector3(HOME + 40.0, floor_y, 0), 285.0 * well)
