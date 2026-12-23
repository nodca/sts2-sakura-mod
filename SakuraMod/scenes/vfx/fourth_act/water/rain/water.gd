extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Rain's water and cloud: flat bands, white foam and round puffs, all under one ink line.
# Her rig and her impact scenes draw with the same functions, so what leaves her is what lands.

# Ink, shade, body and lit top of a heap of puffs.
const FOAM: Array[Color] = [Color(0.10, 0.27, 0.60), Color(0.50, 0.82, 1.0), Color(0.84, 0.96, 1.0), Color.WHITE]
const CLOUD: Array[Color] = [INK, Color(0.20, 0.34, 0.66), Color(0.38, 0.57, 0.86), Color(0.70, 0.87, 1.0)]
const BANDS: Array[Color] = [LIGHT, MID, DEEP, MID]


# The space between two edges of equal length, in flat bands. `cuts` runs 0..1 from `a` to `b`.
func sheet(a: PackedVector2Array, b: PackedVector2Array, cuts: Array, colors: Array[Color]):
	if fade <= 0.01:
		return
	for k in colors.size():
		var c := colors[k]
		for i in a.size() - 1:
			face([a[i].lerp(b[i], cuts[k]), a[i + 1].lerp(b[i + 1], cuts[k]), a[i + 1].lerp(b[i + 1], cuts[k + 1]), a[i].lerp(b[i], cuts[k + 1])], [c, c, c, c])


# A heap of puffs (x, y, radius) reads as one body: every ink first, then every shade, and so on.
# To make it go, shrink the puffs; fading shows where they overlap. Below `lit_to` none is lit.
func puffs(balls: Array[Vector3], tones: Array[Color], rim := 2.4, lit_to := INF):
	for ball in balls:
		if ball.z > 2.0:
			disc(Vector2(ball.x, ball.y), ball.z + rim, tones[0])
	for ball in balls:
		disc(Vector2(ball.x, ball.y), ball.z, tones[1])
	for ball in balls:
		disc(Vector2(ball.x - 0.10 * ball.z, ball.y - 0.15 * ball.z), ball.z * 0.84, tones[2])
	for ball in balls:
		if ball.y < lit_to:
			disc(Vector2(ball.x - 0.16 * ball.z, ball.y - 0.30 * ball.z), ball.z * 0.66, tones[3])


# One drop, round end first along `way`.
func drop(at: Vector2, way: Vector2, size: float):
	if size < 3.0 or fade <= 0.01:
		return
	way = way.normalized()
	var r := size * 0.30
	var tail := at - way * size * 0.78
	var rim := PackedVector2Array()
	for i in 8:
		rim.append(at + way.rotated(lerpf(-1.95, 1.95, i / 7.0)) * r)
	for i in 7:
		var bright := (rim[i] - at).dot(LAMP) > 0.0
		face([tail, rim[i], rim[i + 1]], [LIGHT, LIGHT if bright else MID, LIGHT if bright else MID])
	disc(at + LAMP * r * 0.35, r * 0.26, Color.WHITE)
	rim.append(tail)
	ink(rim, clampf(size * 0.06, 1.0, 2.0))


# Drops thrown from `at` between two angles, falling. `t` in seconds.
func spatter(at: Vector2, t: float, count: int, speed: float, size: float, from := -PI, to := 0.0, floor_y := INF, life := 0.8, seed := 0):
	if t <= 0.0 or t >= life:
		return
	var since := t
	for i in count:
		var r := absf(sin((i + seed) * 12.9898 + 4.1))
		var q := absf(sin((i + seed) * 78.233 + 1.7))
		# They come loose one after another, small at first.
		t = since - 0.12 * life * fposmod(i * 0.618, 1.0)
		if t <= 0.0:
			continue
		var v := Vector2.from_angle(lerpf(from, to, (i + 0.5 + 0.7 * (r - 0.5)) / count)) * speed * (0.45 + 0.65 * q)
		var p := at + Vector2(((i + 0.5) / count - 0.5) * size * 4.0, 0) + v * t + Vector2(0, 850.0 * t * t)
		if p.y < floor_y:
			drop(p, v + Vector2(0, 1700.0 * t), size * (0.45 + 0.65 * r) * smoothstep(0.0, 0.14 * life, t) * (1.0 - smoothstep(life * 0.62, life * 0.88, t)))


# A tongue of water standing on `foot`, leaning `lean` and bending over by `bend` towards its
# tip, where it gathers into a drop.
func tongue(foot: Vector2, lean: float, length: float, width: float, bend := 0.0):
	if length < 10.0 or width < 2.0 or fade <= 0.01:
		return
	var knee := foot + up(lean) * length * 0.55
	var tip := knee + up(lean + bend) * length * 0.45
	# Chosen once: a side picked anew along the bend would swap its edges.
	var hand := signf(up(lean).orthogonal().dot(lit(up(lean))))
	var a := PackedVector2Array()
	var b := PackedVector2Array()
	for i in 17:
		var s := i / 16.0
		var way := foot.lerp(knee, s).direction_to(knee.lerp(tip, s))
		var p := foot.lerp(knee, s).lerp(knee.lerp(tip, s), s) + way.orthogonal() * width * 0.22 * sin(s * 8.0 + foot.x)
		# Broad at the floor, a waist, a round head.
		var half := width * (0.34 + 0.75 * pow(1.0 - s, 2.2) + 0.20 * sin(PI * clampf((s - 0.62) / 0.38, 0.0, 1.0))) * sqrt(1.0 - pow(s, 7.0))
		var side := way.orthogonal() * half * hand
		# Its foot lies on the floor whichever way it leans.
		var level := Vector2(signf(side.x) * half * 1.25, 0.0)
		side = level.lerp(side, smoothstep(0.0, 0.25, s))
		a.append(p + side)
		b.append(p - side)
	sheet(a, b, [0.0, 0.26, 0.68, 1.0], [Color.WHITE, LIGHT, MID])
	line(a, INK, 2.0, 0.85)
	line(b, INK, 2.0, 0.85)
	var on := up(lean + bend)
	drop(tip + on * width * 1.5, on, width * 0.75)


# Water falling straight from `top` to `foot`; `age` runs its streaks. `neck` and `head` round off
# an upper end that has left the cloud and a lower one that has not reached the floor.
func column(top: Vector2, foot: Vector2, width: float, age: float, neck := 0.0, head := 0.0):
	if foot.y - top.y < 8.0 or width < 3.0:
		return
	var a := PackedVector2Array()
	var b := PackedVector2Array()
	for i in 25:
		var s := i / 24.0
		var p := top.lerp(foot, s)
		var full := width * lerpf(1.0, sqrt(minf(s / 0.3, 1.0)), neck) * lerpf(1.0, sqrt(minf((1.0 - s) / 0.3, 1.0)), head)
		a.append(p + Vector2(-full * (0.42 + 0.10 * sin(s * 9.0 - age * 40.0)), 0))
		b.append(p + Vector2(full * (0.42 + 0.10 * sin(s * 11.0 - age * 34.0 + 2.0)), 0))
	sheet(a, b, [0.0, 0.16, 0.40, 0.72, 1.0], [Color.WHITE, LIGHT, MID, DEEP])
	for k in 4:
		var u: float = [0.22, 0.45, 0.60, 0.84][k]
		var at := fposmod(age * 5.0 + k * 0.37, 1.0)
		line([top.lerp(foot, at * 0.75) + Vector2(width * (u - 0.5) * 0.84, 0), top.lerp(foot, at * 0.75 + 0.24) + Vector2(width * (u - 0.5) * 0.84, 0)], Color.WHITE, 3.2, 0.9)
	line(a, INK, 2.4, 0.85)
	line(b, INK, 2.4, 0.85)


# A streak of rain ending at `foot`.
func streak(foot: Vector2, way: Vector2, length: float, width: float, alpha := 0.8):
	var side := way.orthogonal() * width * 0.5
	var c := Color(0.88, 0.97, 1.0, alpha)
	face([foot - way * length, foot + side, foot - side], [Color(LIGHT, 0.0), c, c])


# A ring opening on the floor.
func ripple(at: Vector2, radius: float, alpha := 0.8, width := 2.2):
	if radius < 3.0:
		return
	var ring := PackedVector2Array()
	for i in 25:
		ring.append(at + flat(Vector2.from_angle(i * TAU / 24.0) * radius))
	line(ring, LIGHT, width, alpha)


# Standing water with an uneven rim.
func pool(at: Vector2, radius: float, age: float, alpha := 0.8):
	if radius < 6.0 or alpha * fade <= 0.01:
		return
	var rim := PackedVector2Array()
	for i in 57:
		var a := i * TAU / 56.0
		rim.append(at + flat(Vector2.from_angle(a)) * radius * (0.92 + 0.05 * sin(a * 3.0 + age * 3.0) + 0.04 * sin(a * 7.0 - age * 2.0)))
	for i in 56:
		face([at, rim[i], rim[i + 1]], [Color(MID, alpha * 0.55), Color(DEEP, alpha * 0.75), Color(DEEP, alpha * 0.75)])
	line(rim, LIGHT, 2.6, alpha)
	for k in 3:
		var arc := PackedVector2Array()
		for i in 7:
			arc.append(at + flat(Vector2.from_angle(k * 2.2 + 0.6 + i * 0.11)) * radius * (0.46 + 0.15 * k))
		line(arc, Color.WHITE, 2.4, alpha)


# A breaking wave rolling left. `at` is the floor below its crest, `curl` 0 (a swell) to 1 (the
# lip has come right over), `tail` how far it trails behind in wave heights, `gloom` darkens it.
func wave(at: Vector2, height: float, curl: float, age: float, tail := 1.1, gloom := 0.0):
	if height < 12.0:
		return
	var outer := PackedVector2Array()
	var inner := PackedVector2Array()
	var hub := Vector2(0.0, 0.64)
	for i in 33:
		var s := i / 32.0
		if s <= 0.5:
			var u := s * 2.0
			var swell := 0.5 - 0.5 * cos(PI * u)
			outer.append(Vector2(-tail * (1.0 - u), pow(swell, 1.45) + 0.018 * sin(u * 14.0 - age * 16.0) * (1.0 - u)))
			# From the toe up the hollow of its face.
			inner.append(Vector2(0.46, 0.0).bezier_interpolate(Vector2(0.02, 0.10), Vector2(-0.24, 0.62), Vector2(0.0, 0.80), u))
		else:
			var u := (s - 0.5) * 2.0
			var turn := Vector2(sin(u * curl * 3.0), cos(u * curl * 3.0))
			var r := 0.36 * (1.0 + 0.10 * u)
			outer.append(hub + turn * r)
			inner.append(hub + turn * (r - 0.20 * pow(1.0 - u, 0.8)))
	for i in 33:
		outer[i] = at - outer[i] * height
		inner[i] = at - inner[i] * height
	var tones: Array[Color] = [LIGHT, MID, DEEP, MID, LIGHT]
	for k in tones.size():
		tones[k] = tones[k].lerp(Color(0.04, 0.27, 0.72), gloom)
	sheet(outer, inner, [0.0, 0.10, 0.30, 0.52, 0.76, 1.0], tones)
	# Water drawn up its face and over.
	for k in 9:
		var u: float = [0.17, 0.42, 0.62, 0.86, 0.24, 0.70, 0.36, 0.55, 0.92][k]
		var from := fposmod(age * 1.5 + k * 0.29, 1.0) * 0.86
		var run := PackedVector2Array()
		for i in 7:
			var s := (from + i * 0.022) * 32.0
			run.append(outer[floori(s)].lerp(outer[floori(s) + 1], fposmod(s, 1.0)).lerp(inner[floori(s)].lerp(inner[floori(s) + 1], fposmod(s, 1.0)), u))
		line(run, Color.WHITE, 3.0 + k % 3, 0.85 - 0.5 * gloom)
	line(outer, INK, 3.0, 0.9)
	line(inner, INK, 2.4, 0.8)
	# Foam: heaped along the crest, claws at the lip, and a boil from the toe back.
	var crest: Array[Vector3] = []
	for i in 30:
		var s := lerpf(14.0, 32.0, i / 29.0)
		var p := outer[floori(s)].lerp(outer[mini(floori(s) + 1, 32)], fposmod(s, 1.0))
		var size := (0.024 + 0.040 * smoothstep(0.1, 0.8, i / 29.0)) * (0.8 + 0.3 * sin(i * 2.4 + age * 13.0))
		crest.append(Vector3(p.x, p.y, size * height))
	for i in 6:
		var way := Vector2.from_angle(1.7 + i * 0.42 + 0.25 * sin(age * 9.0 + i))
		var p := outer[32 - i] + way * height * 0.06
		crest.append(Vector3(p.x, p.y, height * (0.038 - 0.003 * i)))
	puffs(crest, FOAM)
	var boil: Array[Vector3] = []
	for i in 27:
		var back := i / 26.0
		var f := lerpf(0.60, -0.92 * tail, pow(back, 1.15))
		var r := fposmod(i * 0.618, 1.0)
		var size := (0.066 - 0.040 * back) * (0.65 + 0.55 * r + 0.12 * sin(i * 3.1 + age * 15.0))
		boil.append(Vector3(at.x - f * height, at.y - height * 0.035 * r * (1.0 - back), height * size))
	puffs(boil, FOAM)
