extends "res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd"
# The chains that bind the Sword on her card: each comes in from the scene, winds once about the blade
# and runs out to the other side. One bursts for every block a player gains, from the point up. She
# tears herself out of the others to strike, and they catch her again when she is home.
# This node draws what lies in front of the blade, `rear` what lies behind it, `lines` the long runs.

const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const BANDS := 4
# Where each band sits on the blade, in the units of the model, from the point up.
const PLACES := [-3.3, -1.8, -0.35, 1.2]
# What the two ends of each band are made fast to, in pixels of the Tokyo Tower painting: the place, the
# floor under it, how much chain is left hanging there, and what holds it. From above the picture
# come those of the tower's top.
enum { NOTHING, SHACKLE, BOLT }
const ENDS := [
	[[Vector2(1600, 985), 985.0, 120.0, BOLT], [Vector2(2090, 985), 985.0, 120.0, BOLT]],
	[[Vector2(1420, 940), 940.0, 150.0, BOLT], [Vector2(2150, 726), 880.0, 110.0, SHACKLE]],
	[[Vector2(1484, 782), 860.0, 60.0, SHACKLE], [Vector2(2075, 520), 880.0, 170.0, SHACKLE]],
	[[Vector2(1440, -60), 860.0, 60.0, NOTHING], [Vector2(2075, 360), 880.0, 200.0, SHACKLE]],
]
# Where the painting lies when there is none to ask: what the game shows on a 16:9 screen.
const USUAL := Transform2D(0.0, Vector2(-1838, -644))
const TURNS := 1.5
# Half the width of a loop, and how far a band runs along the blade.
const GIRTH := 17.0
const RISE := 30.0
const SIZE := 0.82
const STEP := 15.5 * SIZE
const KNOTS := 14
const REEL := 1900.0
const BIND := 0.3
const FLY := 0.85
# The floor under the Sword, where the links come to lie.
const FLOOR := 236.0

enum { HELD, LOOSE, BURST }

var rear := Steel.new()
var lines := Steel.new()
var painting: Control
var state: Array[int] = []
# How long ago each band burst, how much of it is wound about the blade, how far its ends have come back to
# her (below 0 they have yet to start), and how it trembles.
var burst: Array[float] = []
var wound: Array[float] = []
var tied: Array[float] = []
var hum: Array[float] = []
# Both runs of every band: from its fastening to the blade.
var runs: Array[Array] = []
# Links in the air: place, speed, angle, spin, age, life, how near us it lands, seen flat.
var flying: Array[Array] = []
var clock := 0.0


class Run:
	var points := PackedVector2Array()
	var before := PackedVector2Array()
	# Where it lay when it started back to the blade.
	var left := PackedVector2Array()
	var length := 0.0
	# What it measures while it holds her: closer than this it sags.
	var natural := 0.0


func _init():
	super._init()
	# Farther off than the blade, and in the shade.
	lines.self_modulate = Color(0.70, 0.72, 0.88)
	for i in BANDS:
		state.append(HELD)
		burst.append(INF)
		wound.append(1.0)
		tied.append(1.0)
		hum.append(0.0)
		runs.append([Run.new(), Run.new()])


func holds(band: int) -> bool:
	return state[band] != BURST


func is_tied(band: int) -> bool:
	return state[band] == HELD


func tie(band: int, wait: float):
	state[band] = HELD
	burst[band] = INF
	wound[band] = 0.0
	tied[band] = -wait
	for run: Run in runs[band]:
		run.left = run.points.duplicate()


# She tears herself out of whatever still holds her.
func slip():
	for band in BANDS:
		if state[band] == HELD:
			state[band] = LOOSE


func snap(band: int, frame: Transform2D, gently := false):
	if state[band] == BURST:
		return
	if state[band] == HELD and wound[band] > 0.5:
		var middle := frame * Vector2(0, -PLACES[band] * 46.0)
		var broken := links(coil(band, frame), 1.0)
		for run: Run in runs[band]:
			# The run breaks a little way off the blade.
			for link in links(run.points, 1.0):
				if link[0].distance_to(middle) < 120.0:
					broken.append(link)
		for link in broken:
			var at: Vector2 = link[0]
			var i := flying.size()
			var away := (at - middle).normalized()
			var push := lerpf(20.0, 60.0, chance(i, 1.0)) if gently else lerpf(150.0, 430.0, chance(i, 1.0))
			flying.append([at, away * push + Vector2(lerpf(-90, 90, chance(i, 2.0)), -40.0 if gently else lerpf(-300.0, -40.0, chance(i, 3.0))),
					link[1], lerpf(-16.0, 16.0, chance(i, 4.0)), 0.0, FLY * lerpf(0.6, 1.0, chance(i, 5.0)), chance(i, 6.0), link[2]])
		if not gently:
			burst[band] = 0.0
			for other in BANDS:
				hum[other] = 9.0
	state[band] = BURST
	wound[band] = 0.0


# The way of a band about the blade, from its left run to its right one. `z` is above 0 in front.
func coil(band: int, frame: Transform2D) -> PackedVector3Array:
	var path := PackedVector3Array()
	var steps := int(TURNS * 20.0)
	var falls := 1.0 if ENDS[band][0][0].y < ENDS[band][1][0].y else -1.0
	for i in steps + 1:
		var k := i / float(steps)
		var a := TAU * TURNS * k
		var at := frame * Vector2(-cos(a) * GIRTH, -PLACES[band] * 46.0 + RISE * falls * (k - 0.5) + 5.0 * sin(a))
		path.append(Vector3(at.x, at.y, sin(a)))
	return path


# The links along a way: place, angle, whether it is seen flat, and depth.
static func links(way: Variant, much: float) -> Array[Array]:
	var made: Array[Array] = []
	var gone := 0.0
	var next := 0.0
	var k := 0
	for i in int((way.size() - 1) * much):
		var a := Vector2(way[i].x, way[i].y)
		var b := Vector2(way[i + 1].x, way[i + 1].y)
		var long_ := a.distance_to(b)
		while next <= gone + long_ and long_ > 0.001:
			made.append([a.lerp(b, (next - gone) / long_), (b - a).angle(), k % 2 == 0, way[i].z if way is PackedVector3Array else 0.0])
			next += STEP
			k += 1
		gone += long_
	return made


# From the painting into the rig's own room, wherever the camera has it.
func scene() -> Transform2D:
	if not is_instance_valid(painting) and is_inside_tree():
		painting = get_tree().get_first_node_in_group("tokyo_tower") as Control
	return get_global_transform().affine_inverse() * painting.get_global_transform() if is_instance_valid(painting) else USUAL


# `going` once she is falling: what is loose is drawn in and leaves nothing behind.
func step(delta: float, frame: Transform2D, going := false):
	clock += delta
	var room := scene()
	for band in BANDS:
		burst[band] += delta
		hum[band] *= exp(-6.0 * delta)
		if state[band] == HELD:
			var was := tied[band]
			tied[band] = minf(was + delta / BIND, 1.0)
			wound[band] = move_toward(wound[band], 1.0 if tied[band] >= 1.0 else 0.0, delta / 0.16)
			if was < 1.0 and tied[band] >= 1.0:
				hum[band] = 12.0
		else:
			wound[band] = move_toward(wound[band], 0.0, delta / 0.1)
		var path := coil(band, frame)
		for side in 2:
			var end: Array = ENDS[band][side]
			var knot := path[0] if side == 0 else path[-1]
			var run: Run = runs[band][side]
			var from: Vector2 = room * (end[0] as Vector2)
			if state[band] == HELD and (tied[band] >= 0.0 or run.points.is_empty()):
				stretch(run, from, Vector2(knot.x, knot.y), band, side)
			else:
				swing(run, from, (room * Vector2(0, end[1])).y, 0.0 if going else end[2], minf(delta, 0.05))
	for link in flying:
		link[4] += delta
		link[1] += Vector2(0, 1500.0) * delta
		link[0] += link[1] * delta
		link[2] += link[3] * delta
		var ground: float = FLOOR + 26.0 * link[6]
		if link[0].y > ground and link[1].y > 0.0:
			link[0].y = ground
			link[1] *= Vector2(0.5, -0.28)
			link[3] *= 0.4
	flying = flying.filter(func(link): return link[4] < link[5])


# Made fast at both ends: straight while she strains at it, hanging a little when she comes closer.
func stretch(run: Run, from: Vector2, to: Vector2, band: int, side: int):
	var k := clampf(tied[band], 0.0, 1.0)
	k = k * k * (3.0 - 2.0 * k)
	var far := from.distance_to(to)
	# The idle blade bobs about its place; what the run measures is learnt from that.
	run.natural = far + 2.5 if run.natural == 0.0 else lerpf(run.natural, far + 2.5, 0.004)
	var sag := minf(sqrt(maxf(0.375 * far * (run.natural - far), 0.0)), 46.0)
	var across := (to - from).orthogonal().normalized()
	var made := PackedVector2Array()
	for i in KNOTS:
		var t := i / (KNOTS - 1.0)
		var at := from.lerp(to, t) + Vector2(0, sag * 4.0 * t * (1.0 - t))
		at += across * hum[band] * sin(PI * 3.0 * t) * sin(clock * 62.0 + side * 1.7)
		made.append(run.left[i].lerp(at, k) if k < 1.0 and not run.left.is_empty() else at)
	run.before = run.points if not run.points.is_empty() else made.duplicate()
	run.points = made
	run.length = far


# Let go at the blade: it whips back and hangs from its fastening, or lies on the floor.
func swing(run: Run, from: Vector2, ground: float, keep: float, delta: float):
	run.length = move_toward(run.length, keep, REEL * delta)
	var part := run.length / (KNOTS - 1.0)
	for i in range(1, KNOTS):
		var at := run.points[i]
		run.points[i] = at + (at - run.before[i]).limit_length(70.0) * 0.97 + Vector2(0, 1900.0 * delta * delta)
		run.before[i] = at
	for again in 10:
		run.points[0] = from
		for i in KNOTS - 1:
			var off := run.points[i + 1] - run.points[i]
			# It folds between two links, but none of them grows shorter.
			var pull := off.normalized() * (off.length() - part)
			if i > 0:
				run.points[i] += pull * 0.5
				run.points[i + 1] -= pull * 0.5
			else:
				run.points[i + 1] -= pull
		for i in range(1, KNOTS):
			# It does not lie quite straight.
			var floor_ := ground + 5.0 * sin(i * 1.15 + from.x)
			if run.points[i].y > floor_:
				run.points[i].y = floor_
				run.before[i].x = lerpf(run.before[i].x, run.points[i].x, 0.3)


# `frame` puts the blade's own plane (x across, y down to the point) into the room.
func paint_on(frame: Transform2D, heat: float):
	wipe()
	rear.wipe()
	lines.wipe()
	var room := scene()
	for band in BANDS:
		for side in 2:
			var run: Run = runs[band][side]
			if run.length < STEP:
				continue
			var end: Array = ENDS[band][side]
			if end[3] != NOTHING:
				lines.ring(room * (end[0] as Vector2), 0.0 if end[3] == BOLT else PI * 0.5, 2, 1.25 if end[3] == BOLT else 0.85)
			for link in links(run.points, 1.0):
				lines.ring(link[0], link[1], int(link[2]), SIZE)
		var made := links(coil(band, frame), wound[band])
		for link in made:
			(self if link[3] >= 0.0 else rear).ring(link[0], link[1], int(link[2]), SIZE)
		if state[band] == HELD and wound[band] > 0.0 and wound[band] < 1.0 and not made.is_empty():
			glint(made[-1][0], 24.0, 0.4, heat)
		elif state[band] == LOOSE and wound[band] > 0.0:
			glint(frame * Vector2(0, -PLACES[band] * 46.0), 44.0 * sin(PI * wound[band]), 0.3, heat)
		if burst[band] < 0.22:
			var k: float = burst[band] / 0.22
			var at: Vector2 = frame * Vector2(0, -PLACES[band] * 46.0)
			glint(at, 74.0 * sin(PI * sqrt(k)), 0.3, heat)
			for i in 9:
				var way := Vector2.from_angle(TAU * (i + chance(i, band + 1.0)) / 9.0)
				splinter(at + way * (18.0 + 74.0 * (1.0 - pow(1.0 - k, 2.5))), way, 34.0 * (1.0 - k), 3.0 * (1.0 - k), heat)
	for link in flying:
		ring(link[0], link[2], int(link[7]), SIZE * (1.0 - smoothstep(0.55, 1.0, link[4] / link[5])))
	done()
	rear.done()
	lines.done()


func clear():
	flying.clear()
	for band in BANDS:
		for run: Run in runs[band]:
			run.length = 0.0
