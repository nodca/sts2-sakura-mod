extends "void.gd"
# Her death, over her rig's Death clip and on the same clock: cracks run over the wall from
# both her palms, it breaks along them and drifts apart, and as she fades from the hem up
# (standee_nothing.gdshader) she turns to feathers, those of her head wings last.

const SCORE := preload("score.json")
const FPS := 24.0
const WALL := 196.0
# Where her palms are when the cracks start, the frames on which they jump further, and how far.
const PALMS: Array[Vector2] = [Vector2(-74, -27), Vector2(66, -27)]
const JUMPS := {2.0: 62.0, 6.5: 70.0, 10.5: 80.0, 14.0: 150.0}
const BREAK := 16.5
# Half her width at heights from her centre, hem to wing tips.
const FIGURE: Array[Vector2] = [Vector2(170, 92), Vector2(100, 66), Vector2(40, 66), Vector2(-20, 78),
	Vector2(-80, 56), Vector2(-120, 34), Vector2(-150, 26), Vector2(-185, 38)]
const FEATHERS := 58
const WING_FEATHERS := 6

class Shard:
	var points: PackedVector2Array
	# How strongly the edge from each point shows.
	var edges: PackedFloat32Array
	var centre: Vector2
	var drift: Vector2
	var turn: float
	var tumble: float
	var late: float

class Plume:
	var from: Vector2
	var start: float
	var life: float
	var size: float
	var away: Vector2
	var angle: float
	var sway: float
	var falls: bool

var age := 0.0
var shards: Array[Shard] = []
var plumes: Array[Plume] = []
var down := Brush.new()
var chance := RandomNumberGenerator.new()


func _ready():
	chance.seed = 7
	down.tint = {&"edge": Color.WHITE, &"ice": Color(0.90, 0.96, 1.0), &"cyan": Color(0.68, 0.83, 0.98), &"deep": Color(0.45, 0.62, 0.90)}
	down.samples = 12
	add_child(down)
	break_up()
	pluck()
	paint()


func _process(delta: float):
	age += delta
	paint()


# Cells round points that crowd about her palms, so that the cracks radiate from there.
func break_up():
	var seeds: Array[Vector2] = []
	for at in PALMS:
		for i in 5:
			seeds.append(at + Vector2.from_angle((i + chance.randf_range(-0.28, 0.28)) * TAU / 5.0) * chance.randf_range(28.0, 42.0))
	for ring: Vector2 in [Vector2(6, 104), Vector2(12, 164)]:
		for i in int(ring.x):
			var at := Vector2.from_angle((i + 0.5 + chance.randf_range(-0.3, 0.3)) * TAU / ring.x) * (ring.y + chance.randf_range(-14.0, 14.0))
			if seeds.all(func(other: Vector2): return other.distance_to(at) > 34.0):
				seeds.append(at)
	for own in seeds:
		var cell := PackedVector2Array()
		for i in 56:
			cell.append(Vector2.from_angle(i * TAU / 56.0) * WALL)
		for other in seeds:
			if other != own:
				cell = nearer(cell, own, other)
		if cell.size() < 3:
			continue
		var shard := Shard.new()
		cell = splinter(cell, shard.edges)
		for p in cell:
			shard.centre += p / cell.size()
		for p in cell:
			shard.points.append(p - shard.centre)
		var out := shard.centre / WALL
		shard.drift = (out + Vector2.from_angle(chance.randf() * TAU) * 0.22) * chance.randf_range(95.0, 175.0)
		shard.turn = chance.randf_range(-1.1, 1.1)
		shard.tumble = chance.randf_range(1.2, 3.2)
		shard.late = chance.randf_range(0.0, 0.25)
		shards.append(shard)


# Breaks the straight edges of a cell up; both neighbours of an edge get the same line.
static func splinter(cell: PackedVector2Array, edges: PackedFloat32Array) -> PackedVector2Array:
	var points := PackedVector2Array()
	for i in cell.size():
		var a := cell[i]
		var b := cell[(i + 1) % cell.size()]
		var rim := a.length() > WALL - 1.0 and b.length() > WALL - 1.0
		var length := a.distance_to(b)
		var steps := 1 if rim else maxi(1, roundi(length / 15.0))
		var middle := (a + b) * 0.5
		var strength := 1.0 if rim else 0.35 + 0.65 * fposmod(sin(roundf(middle.x) * 12.9 + roundf(middle.y) * 78.2) * 437.5, 1.0)
		# From the same end whichever cell asks.
		var turned := a.x > b.x
		var first := b if turned else a
		var way := (a - b if turned else b - a) / maxf(length, 0.001)
		for k in steps:
			var n := steps - k if turned else k
			var off := 0.0 if k == 0 else (fposmod(sin(roundf(middle.x) * 3.7 + roundf(middle.y) * 9.1 + n * 51.3) * 437.5, 1.0) - 0.5) * minf(13.0, length * 0.3)
			points.append(first + way * (length * n / steps) + way.orthogonal() * off)
			edges.append(strength)
	return points


# The part of `cell` closer to `own` than to `other`.
static func nearer(cell: PackedVector2Array, own: Vector2, other: Vector2) -> PackedVector2Array:
	var way := other - own
	var limit := way.dot((own + other) * 0.5)
	var kept := PackedVector2Array()
	for i in cell.size():
		var a := cell[i]
		var b := cell[(i + 1) % cell.size()]
		var da := way.dot(a) - limit
		var db := way.dot(b) - limit
		if da <= 0.0:
			kept.append(a)
		if (da < 0.0 and db > 0.0) or (da > 0.0 and db < 0.0):
			kept.append(a.lerp(b, da / (da - db)))
	return kept


func pluck():
	for i in FEATHERS + WING_FEATHERS:
		var wing := i >= FEATHERS
		var plume := Plume.new()
		var y := chance.randf_range(-178.0, -150.0) if wing else lerpf(168.0, -140.0, (i + chance.randf()) / FEATHERS)
		var wide := half_width_at(y)
		var side := -1.0 if i % 2 else 1.0
		var x := side * chance.randf_range(16.0, 40.0) if wing else wide * chance.randf_range(-0.95, 0.95)
		plume.from = Vector2(x, y)
		plume.start = gone_at(y) / FPS
		plume.life = chance.randf_range(1.05, 1.3) if wing else chance.randf_range(0.8, 1.25)
		plume.size = chance.randf_range(40.0, 50.0) if wing else chance.randf_range(18.0, 34.0)
		plume.away = Vector2(side * chance.randf_range(30.0, 70.0), 46.0) if wing \
			else Vector2(x * 0.7 + chance.randf_range(-34.0, 34.0), -chance.randf_range(60.0, 150.0))
		plume.angle = side * chance.randf_range(0.5, 0.9) - PI * 0.5 if wing else -PI * 0.5 + chance.randf_range(-1.1, 1.1)
		plume.sway = chance.randf_range(0.0, TAU)
		plume.falls = wing
		plumes.append(plume)


static func half_width_at(y: float) -> float:
	for i in range(1, FIGURE.size()):
		if y >= FIGURE[i].x:
			return remap(y, FIGURE[i - 1].x, FIGURE[i].x, FIGURE[i - 1].y, FIGURE[i].y)
	return FIGURE[-1].y


# The frame on which the fade reaches a height; the same edge as standee_nothing.gdshader.
static func gone_at(y: float) -> float:
	var share := (1.0 - (y + 200.0) / 400.0) / 1.12
	var keys: Array = SCORE.data.clips.Death.keys
	for i in keys.size():
		if keys[i][2] >= share:
			return i
	return keys.size()


func paint():
	wipe(age)
	down.wipe(age)
	var frame := age * FPS
	# The wall gives a last sigh outward as it goes.
	var t := (frame - BREAK) / 9.0
	if t > 0.0 and t < 1.0:
		for i in 16:
			var ray := Vector2.from_angle(i * TAU / 16.0 + 0.3 * sin(i * 2.7))
			var far := 1.24 + 0.16 * sin(i * 4.1)
			brush.stroke(PackedVector2Array([ray * WALL * 1.02, ray * WALL * far]), t * t, 1.0 - pow(1.0 - t, 2.0), 5.0, 1.0 - t)
	for plume in plumes:
		var u := (age - plume.start) / plume.life
		if u <= 0.0 or u >= 1.0:
			continue
		var run := 1.0 - pow(1.0 - u, 1.7)
		var rock := sin(u * 5.0 + plume.sway)
		var at := plume.from + plume.away * (u * u if plume.falls else run) + Vector2(rock * 12.0, 0.0) * u
		if plume.falls:
			at += Vector2(plume.away.x * 0.4 * u, -26.0 * sin(minf(u * 1.6, 1.0) * PI))
		var along := Vector2.from_angle(plume.angle + rock * 0.45)
		var length := plume.size * smoothstep(0.0, 0.12, u)
		var bow := along.orthogonal() * length * 0.16 * signf(plume.sway - PI)
		down.stroke(Brush.curve(at - along * length * 0.5, at + bow, at + along * length * 0.5), 0.0, 1.0, length * 0.17,
			1.0 - smoothstep(0.6, 1.0, u), 0.6, 0.35, 0.3, signf(plume.sway - PI))
	down.done()
	done()
	queue_redraw()


func _draw():
	var frame := age * FPS
	if frame < BREAK:
		var reach := 0.0
		for jump: float in JUMPS:
			reach += JUMPS[jump] * (1.0 - pow(1.0 - clampf((frame - jump) / 2.5, 0.0, 1.0), 3.0))
		if reach > 0.0:
			for shard in shards:
				crack(shard, reach)
		return
	var u := (frame - BREAK) / FPS
	for shard in shards:
		var alpha := 1.0 - smoothstep(0.35 + shard.late, 0.95 + shard.late, u)
		if alpha <= 0.0:
			continue
		var run := 1.0 - exp(-2.8 * u)
		var nearer_by := 1.0 + 0.22 * run * (1.0 - shard.centre.length() / WALL)
		# Turning over as it drifts.
		var flat := Vector2(cos(shard.tumble * u), 1.0) * nearer_by
		draw_set_transform_matrix(Transform2D(shard.turn * run, flat, 0.0, shard.centre + shard.drift * run + Vector2(0, 26.0 * u * u)))
		# Edge on there is nothing of it to see.
		alpha *= smoothstep(0.05, 0.24, absf(flat.x))
		if alpha <= 0.01:
			continue
		var tints := PackedColorArray()
		for p in shard.points:
			var lit := clampf(0.5 - (p.x + p.y) / 110.0, 0.0, 1.0)
			tints.append(Color(Color(0.05, 0.09, 0.18).lerp(Color(0.52, 0.80, 0.98), lit * lit), (0.42 + 0.22 * lit) * alpha))
		draw_polygon(shard.points, tints)
		# Its thickness catches the light on the sides turned up and to the left.
		for i in shard.points.size():
			var a := shard.points[i]
			var b := shard.points[(i + 1) % shard.points.size()]
			var lit := clampf(0.35 + 0.75 * (a + b).normalized().rotated(shard.turn * run).dot(Vector2(-0.6, -0.8)), 0.0, 1.0)
			draw_line(a, b, Color(0.25, 0.55, 0.98, (0.12 + 0.3 * lit) * alpha), 5.0)
			draw_line(a, b, Color(0.88, 0.98, 1.0, (0.16 + 0.84 * lit) * alpha), 1.0 + 1.6 * lit, true)


# The edges of a piece as far as the cracks have come. Both its neighbours draw an edge alike.
func crack(shard: Shard, reach: float):
	for i in shard.points.size():
		var a := shard.points[i] + shard.centre
		var b := shard.points[(i + 1) % shard.points.size()] + shard.centre
		if a.length() > WALL - 1.0 and b.length() > WALL - 1.0:
			continue
		var steps := maxi(1, ceili(a.distance_to(b) / 9.0))
		for k in steps:
			var from := a.lerp(b, float(k) / steps)
			var to := a.lerp(b, float(k + 1) / steps)
			var middle := (from + to) * 0.5
			var ahead := reach - minf(middle.distance_to(PALMS[0]), middle.distance_to(PALMS[1]))
			if ahead <= 0.0:
				continue
			var wide := clampf(ahead / 90.0, 0.25, 1.0) * shard.edges[i]
			draw_line(from, to, Color(0.03, 0.06, 0.14, 0.45), 4.5 * wide)
			draw_line(from, to, Color(0.9, 0.99, 1.0, 0.3 + 0.65 * wide), 0.8 + 1.5 * wide, true)
