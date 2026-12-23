extends "window.gd"
# Watery's dragon: it pours out of a pool behind her, strikes, and breaks on its target while
# the rest of its body is still coming.

# Where the pool lies, from the middle of her standee.
const POOL := Vector3(180, 250, 40)
# How fast the body runs on into the blow, in room units a second.
const POUR := 5200.0
# What is left of the pool drains in this long.
const DRAIN := 0.75

var track: Curve3D
var total := 0.0
var length := 1500.0
var girth := 46.0
# The share of the track it has climbed when it pauses over her head; an echo never pauses.
var perch := 0.0
var head := 0.0
var gape := 0.0
# Seconds since the bite, or -1 while she still holds it.
var loose := -1.0
var busy := false


# `fill` is how much stored water an echo is made of, 0 to 1. The first strike coils over her.
func rise(target: Vector2, echo: bool, fill: float):
	var from := Vector3(target.x, target.y, 40)
	var points: Array[Vector3] = [POOL]
	if echo:
		# The more water, the thicker it is and the higher it leaps.
		girth = lerpf(26.0, 60.0, fill)
		length = lerpf(800.0, 1500.0, fill)
		var lift := lerpf(-40.0, -430.0, fill)
		points.append_array([Vector3(lerpf(200, 330, fill), lerpf(190, 60, fill), -60), Vector3(lerpf(120, 210, fill), lerpf(90, -190, fill), -180)])
		for k: Vector2 in [Vector2(0.10, 0.8), Vector2(0.38, 1.0), Vector2(0.68, 0.7)]:
			points.append(Vector3(lerpf(60.0, target.x, k.x), lerpf(60.0, target.y, k.x) + lift * k.y, lerpf(-90.0, 60.0, k.x)))
	else:
		girth = 46.0
		length = 1500.0
		points.append_array([Vector3(250, 185, 0), Vector3(360, 5, -180), Vector3(280, -165, -260), Vector3(110, -200, -200),
			Vector3(-10, -275, -60), Vector3(-20, -375, 0), Vector3(-140, -425, 40), Vector3(-280, -375, 90)])
		var top := Vector2(-280, -375)
		points.append(Vector3(lerpf(top.x, target.x, 0.27), lerpf(top.y, target.y, 0.27) + 10.0, 60))
		points.append(Vector3(lerpf(top.x, target.x, 0.59), lerpf(top.y, target.y, 0.59) - 50.0, 40))
		points.append(Vector3(lerpf(top.x, target.x, 0.84), lerpf(top.y, target.y, 0.84) - 62.0, 40))
	points.append(from)
	track = path(points)
	total = track.get_baked_length()
	perch = 0.0 if echo else track.get_closest_offset(flip(Vector3(-175, -423, 50))) / total
	loose = -1.0
	busy = true
	head = 0.0
	var area := Rect2(target, Vector2.ZERO).grow(260.0).expand(Vector2(620, 400)).expand(Vector2(0, -700))
	open(area)
	follow(0.0)


# `t` runs from 0 as she calls it to 1 at the bite.
func follow(t: float):
	if perch > 0.0:
		var climb := 1.0 - pow(1.0 - clampf(t / 0.62, 0.0, 1.0), 2.2)
		var strike := pow(clampf((t - 0.68) / 0.32, 0.0, 1.0), 1.9)
		head = (perch - 0.03) * climb + 0.03 * smoothstep(0.45, 0.74, t)
		head = lerpf(head, 1.0, strike)
		gape = 0.12 + 0.30 * smoothstep(0.35, 0.58, t) - 0.12 * smoothstep(0.62, 0.74, t) + 0.55 * smoothstep(0.76, 0.92, t)
	else:
		head = lerpf(t, t * t, 0.55)
		gape = 0.15 + 0.60 * smoothstep(0.35, 0.8, t)
	gape -= 0.6 * smoothstep(0.97, 1.0, t)
	pose()


func bite():
	follow(1.0)
	loose = 0.0


func advance(delta: float):
	if not busy:
		return
	flow(delta)
	if loose >= 0.0:
		loose += delta
		if loose > DRAIN:
			leave()
			return
		pose()
	else:
		pose()


func leave():
	busy = false
	close()


func pose():
	var front := head * total
	var tail := maxf(0.0, front - length)
	if loose > 0.0:
		tail += loose * POUR * lerpf(0.4, 1.0, minf(loose / 0.2, 1.0))
	var there := front - tail > 60.0
	water.get_node("Dragon").visible = there
	shape.set_shader_parameter("headless", loose > 0.03)
	if there:
		shape.set_shader_parameter("gape", gape)
		shape.set_shader_parameter("rooted", 1.0 - smoothstep(0.0, 500.0, tail))
		lay(track, tail, front, girth * (0.55 + 0.45 * smoothstep(0.0, 0.3, head)))
	# The pool opens as she calls, and closes once the tail has left it.
	var wide := smoothstep(0.0, 0.12, head) * (1.0 - smoothstep(0.25, DRAIN, maxf(loose, 0.0)))
	var size := girth / 46.0
	pool(0, POOL - Vector3(0, 12, 60), 230.0 * size * wide)
	var mouth := minf(0.42, head * 2.6) + 0.04 * sin(age * 11.0)
	if tail > 0.0:
		mouth = maxf(mouth, 0.42 + 0.58 * clampf(tail / (total - length + 1.0) * 0.7 + maxf(loose, 0.0) * 1.6, 0.0, 1.0))
	crown(0, POOL, Vector3(0, 1, 0.42), 165.0 * size, clampf(mouth, 0.0, 1.0))
