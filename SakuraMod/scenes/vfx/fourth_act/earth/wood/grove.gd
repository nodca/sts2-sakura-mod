extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# What Wood grows: round cel-shaded roots and the pointed two-tone leaves of her own cloak, in
# the colours of her pigments.png. The rig and the impact scene draw with the same functions, so
# the roots that wait round a target are the ones that tighten on it. Positions on a target are
# measured from the floor under it.

const BARK_DARK := Color(0.16, 0.16, 0.17)
const BARK := Color(0.34, 0.30, 0.23)
const BARK_LIT := Color(0.60, 0.53, 0.35)
const SAP := Color(0.05, 0.12, 0.16)
const SOIL := Color(0.10, 0.09, 0.12)
const CLOD := Color(0.30, 0.25, 0.24)
const CLOD_LIT := Color(0.50, 0.42, 0.36)
# The shaded and the lit half of a leaf, from the under-layers of her cloak to its edge.
const LEAVES := [
	[Color(0.14, 0.32, 0.28), Color(0.29, 0.49, 0.33)],
	[Color(0.20, 0.41, 0.30), Color(0.46, 0.64, 0.38)],
	[Color(0.29, 0.50, 0.33), Color(0.63, 0.76, 0.46)],
	[Color(0.44, 0.61, 0.38), Color(0.80, 0.87, 0.57)],
]


static func bend(a: Vector2, b: Vector2, c: Vector2, count := 16) -> PackedVector2Array:
	var path := PackedVector2Array()
	for i in count:
		var s := i / (count - 1.0)
		path.append(a.lerp(b, s).lerp(b.lerp(c, s), s))
	return path


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


# A round root or stem along `path`. The light falls across it as on a cylinder, in three flat
# tones, so it holds together as it winds. `cut` ends belong to something longer.
func root(path: PackedVector2Array, widths: PackedFloat32Array, tones: Array = [BARK_DARK, BARK, BARK_LIT], cut := false):
	var last := path.size() - 1
	if last < 1:
		return
	var sides := PackedVector2Array()
	for i in last + 1:
		sides.append(path[maxi(i - 1, 0)].direction_to(path[mini(i + 1, last)]).orthogonal())
	for tone in 3:
		var points := PackedVector2Array()
		var colors := PackedColorArray()
		var triangles := PackedInt32Array()
		for i in last + 1:
			var across := Vector2(-1.0, 1.0)
			if tone > 0:
				var tilt := atan(sides[i].dot(LAMP))
				var bright: float = [0.0, 0.66, 0.965][tone] / Vector2(sides[i].dot(LAMP), 1.0).length()
				var spread := acos(minf(bright, 1.0))
				across = Vector2(sin(maxf(tilt - spread, -PI * 0.5)), sin(minf(tilt + spread, PI * 0.5)))
			points.append(path[i] + sides[i] * widths[i] * across.x)
			points.append(path[i] + sides[i] * widths[i] * across.y)
			colors.append(tones[tone])
			colors.append(tones[tone])
			if i < last:
				var k := i * 2
				triangles.append_array([k, k + 1, k + 2, k + 1, k + 3, k + 2])
		solid(points, colors, triangles)
	# Two broken lines of grain.
	for g in 2:
		var grain := PackedVector2Array()
		for i in range(int(last * (0.10 + 0.38 * g)), int(last * (0.46 + 0.40 * g))):
			if widths[i] > 7.0:
				grain.append(path[i] + sides[i] * widths[i] * (0.30 - 0.62 * g))
		if grain.size() > 3:
			line(grain, tones[0], 1.5, 0.75)
	var left := PackedVector2Array()
	var right := PackedVector2Array()
	var widest := 0.0
	for i in last + 1:
		left.append(path[i] + sides[i] * widths[i])
		right.append(path[i] - sides[i] * widths[i])
		widest = maxf(widest, widths[i])
	var rim := clampf(widest * 0.14, 1.2, 2.4)
	if cut:
		line(left, SAP, rim)
		line(right, SAP, rim)
	else:
		right.reverse()
		left.append_array(right)
		line(left, SAP, rim)


# One leaf of her cloak: `way` points from its stalk to its tip. `turn` (-1..1) is how far it
# has rolled about its rib: edge on at 0, its other face below.
func leaf(at: Vector2, way: Vector2, length: float, tone: int, turn := 1.0, curl := 0.12):
	if length < 5.0:
		return
	const STEPS := 9
	var side := way.orthogonal()
	var broad := length * 0.27 * maxf(absf(turn), 0.10)
	var rib := PackedVector2Array()
	var left := PackedVector2Array()
	var right := PackedVector2Array()
	for i in STEPS + 1:
		var s := i / float(STEPS)
		var half := broad * pow(sin(PI * pow(s, 0.68)), 0.85) * (1.12 - 0.34 * s)
		var mid := at + way * length * s + side * length * curl * s * s * signf(turn)
		rib.append(mid)
		left.append(mid + side * half)
		right.append(mid - side * half)
	var pair: Array = LEAVES[clampi(tone, 0, LEAVES.size() - 1)]
	var left_lit := side.dot(LAMP) * signf(turn) > 0.0
	for half in 2:
		var edge := left if half == 0 else right
		var color: Color = pair[1] if (half == 0) == left_lit else pair[0]
		var points := rib.duplicate()
		points.append_array(edge)
		var colors := PackedColorArray()
		colors.resize(points.size())
		colors.fill(color)
		var triangles := PackedInt32Array()
		for i in STEPS:
			triangles.append_array([i, i + 1, i + STEPS + 1, i + 1, i + STEPS + 2, i + STEPS + 1])
		solid(points, colors, triangles)
	var rim := clampf(length * 0.018, 0.9, 1.7)
	line(rib.slice(0, STEPS - 1), SAP, rim * 0.7, 0.6)
	right.reverse()
	left.append_array(right)
	line(left, SAP, rim, 0.95)


# Where something has broken through the floor: a dark tear with clods heaved up round it.
func tear(at: Vector2, reach: float, seed := 0):
	if reach < 5.0:
		return
	var points := PackedVector2Array([at])
	var colors := PackedColorArray([SOIL])
	var triangles := PackedInt32Array()
	const SIDES := 14
	for i in SIDES:
		var r := reach * (0.74 + 0.42 * chance(i, seed + 0.3))
		points.append(at + flat(Vector2.from_angle(i * TAU / SIDES) * r))
		colors.append(SOIL)
		triangles.append_array([0, i + 1, (i + 1) % SIDES + 1])
	solid(points, colors, triangles)
	for i in 7:
		var a := i * TAU / 7.0 + chance(i, seed + 1.1)
		clod(at + flat(Vector2.from_angle(a) * reach * (0.95 + 0.2 * chance(i, seed))), reach * (0.13 + 0.13 * chance(i, seed + 2.2)), a)


# The clods in front of a foot, which hide where it goes into the floor.
func heap(at: Vector2, reach: float, seed := 0):
	for i in 6:
		var a := PI * (0.02 + 0.19 * i)
		clod(at + flat(Vector2.from_angle(a) * reach) * Vector2(0.95, 1.1), reach * (0.22 + 0.16 * chance(i, seed + 6.0)), a + i)


func clod(at: Vector2, size: float, angle: float):
	if size < 1.5:
		return
	var ring := PackedVector2Array()
	for i in 5:
		ring.append(at + Vector2.from_angle(angle + i * TAU / 5.0) * size * (1.0 if i % 2 else 0.78))
	var top := at + LAMP * size * 0.25
	for i in 5:
		var a := ring[i]
		var b := ring[(i + 1) % 5]
		face([top, a, b], [CLOD, CLOD, CLOD] if (a + b - at * 2.0).dot(LAMP) < 0.0 else [CLOD_LIT, CLOD_LIT, CLOD_LIT])
	ring.append(ring[0])
	line(ring, SAP, 1.4)


# Clods thrown up where the floor breaks. `t` in seconds.
func clods(at: Vector2, t: float, count: int, speed: float, size: float, wide := 60.0, seed := 0):
	if t <= 0.0:
		return
	for i in count:
		var from := at + Vector2((chance(i, seed + 0.7) - 0.5) * 2.0 * wide, 0.0)
		var way := Vector2((chance(i, seed + 1.9) - 0.5) * 1.1, -0.6 - 0.4 * chance(i, seed + 3.1)) * speed
		var p := from + way * t + Vector2(0, 1500.0 * t * t)
		if p.y < at.y + 8.0:
			clod(p, size * (0.45 + 0.75 * chance(i, seed + 4.3)), i + t * 9.0)


# Leaves shaken loose: flung from `at`, then rocking down and gone by shrinking.
func flurry(at: Vector2, t: float, count: int, reach: float, size: float, life := 1.0, seed := 0, spread := Vector2.ZERO):
	if t <= 0.0 or t >= life:
		return
	for i in count:
		var a := (i + 0.6 * chance(i, seed)) * TAU / count
		var out := Vector2.from_angle(a) * reach * (0.45 + 0.75 * chance(i, seed + 2.7))
		var p := at + spread * Vector2(cos(i * 2.4), sin(i * 3.7)) + out * (1.0 - exp(-5.0 * t)) + Vector2(24.0 * sin(t * 5.0 + i), 190.0 * t * t)
		var left := 1.0 - smoothstep(life * 0.55, life, t)
		leaf(p, Vector2.from_angle(a + 3.2 * t * (1.0 if i % 2 else -1.0)), size * (0.6 + 0.6 * chance(i, seed + 5.0)) * left, i % 4, cos(t * 7.0 + i * 1.9))


# Roots wound round whoever stands at the origin. `head` is how much of the way up they have
# climbed, `tight` how hard they hold, `leafy` how far their leaves are out.
const TURNS := 1.35


func snare(count: int, head: float, tight: float, height: float, thick: float, leafy := 0.0, thin := 1.0):
	if head <= 0.03 or thin <= 0.03:
		return
	for i in count:
		var foot := around(i, count, 0.0, tight, height)
		tear(Vector2(foot.x, foot.y), 44.0 * minf(head * 4.0, 1.0) * thin, i)
	# What passes behind the body first, then what crosses in front of it.
	for front in [false, true]:
		for i in count:
			coil(i, count, head, tight, height, thick * (1.0 - 0.13 * (i % 2)) * thin, front)
	for i in count:
		heap(around(i, count, 0.0, tight, height) + Vector2(0, 4), 40.0 * minf(head * 4.0, 1.0) * thin, i)
	if leafy <= 0.02:
		return
	for i in count:
		for k in 5:
			var s := 0.14 + 0.17 * k + 0.05 * (i % 2)
			var turn := angle(i, count, s)
			if s > head - 0.05 or sin(turn) < -0.25:
				continue
			var up := 1.0 if (k + i) % 2 else -1.0
			var way := Vector2(cos(turn) * 0.9 + 0.35 * up, -0.55 * up - 0.25).normalized()
			leaf(around(i, count, s, tight, height), way, (44.0 + 18.0 * chance(k, i)) * leafy * thin, 1 + (k + i) % 3)


static func angle(i: int, count: int, s: float) -> float:
	return i * TAU / count + 0.55 + TAU * TURNS * s


static func around(i: int, count: int, s: float, tight: float, height: float) -> Vector2:
	var a := angle(i, count, s)
	var body := lerpf(140.0, 84.0, tight) * (1.0 - 0.16 * s)
	var radius := lerpf(158.0, body, smoothstep(0.0, 0.24, s))
	return Vector2(cos(a) * radius, -height * s + sin(a) * radius * lerpf(0.20, 0.30, minf(s * 4.0, 1.0)))


func coil(i: int, count: int, head: float, tight: float, height: float, thick: float, front: bool):
	const STEPS := 72
	var run := PackedVector2Array()
	var widths := PackedFloat32Array()
	for j in STEPS + 1:
		var s := head * j / STEPS
		var a := angle(i, count, s)
		# It slips out of sight behind the body rather than stopping at its edge.
		var seen := 1.0 if front else smoothstep(0.34, 0.86, absf(cos(a)))
		# A little of each half runs on under the other, so no gap opens at the turn.
		var mine := sin(a) >= -0.06 if front else sin(a) <= 0.10 and seen > 0.04
		if mine:
			run.append(around(i, count, s, tight, height))
			var knots := 1.0 + 0.10 * sin(s * 31.0 + i * 2.0) + 0.06 * sin(s * 57.0 + i)
			widths.append(maxf(0.4, thick * lerpf(1.25, 0.74, s) * knots * seen * minf(1.0, pow((head - s) * 5.0, 0.7))))
		if run.size() > 0 and (not mine or j == STEPS):
			if run.size() > 2:
				root(run, widths, [BARK_DARK, BARK, BARK_LIT] if front else [BARK_DARK, BARK_DARK.lerp(BARK, 0.45), BARK], j < STEPS)
			run = PackedVector2Array()
			widths = PackedFloat32Array()


# A root that goes along the floor from `from` to `to` by heaving out of it and diving back in.
# `head` is how far it has come, `sunk` how far it has gone under again.
func burrow(from: Vector2, to: Vector2, head: float, sunk: float, hops: int, lift: float, thick: float, seed := 0):
	if head <= 0.01 or sunk >= 0.99:
		return
	for k in hops:
		var out := clampf(head * (hops + 0.4) - k, 0.0, 1.0)
		if out <= 0.02:
			break
		# No two heaves alike: long and low, short and high, and thinner the farther it goes.
		var a := from.lerp(to, (k + (0.55 * chance(k, seed) if k else 0.0)) / hops)
		var b := from.lerp(to, (k + 0.72 + 0.62 * chance(k + 1, seed) - 0.30 * chance(k, seed + 1.0)) / hops)
		var skew := lerpf(0.65, 1.5, chance(k, seed + 3.0))
		var girth := thick * lerpf(1.15, 0.72, k / float(hops))
		var high := lift * (0.40 + 0.85 * chance(k, seed + 2.0)) * (1.0 - sunk) * smoothstep(0.0, 0.6, out)
		var left := 1.0 - 0.8 * sunk
		tear(a, 34.0 * left, seed + k)
		if out > 0.75:
			tear(b, 36.0 * left * smoothstep(0.75, 1.0, out), seed + k + 40)
		var path := PackedVector2Array()
		var widths := PackedFloat32Array()
		for j in 21:
			var u := out * j / 20.0
			path.append(a.lerp(b, u) + Vector2(0, -high * pow(sin(PI * pow(u, skew)), 0.8)))
			widths.append(maxf(0.5, girth * left * (1.0 + 0.09 * sin(u * 17.0 + k * 2.0) + 0.06 * sin(u * 31.0 + k)) * (1.0 if out >= 1.0 else minf(1.0, (1.0 - j / 20.0) * 3.0 + 0.05))))
		root(path, widths, [BARK_DARK, BARK, BARK_LIT], out >= 1.0)
		heap(a + Vector2(0, 3), 27.0 * left, seed + k)
		if out > 0.9:
			heap(b + Vector2(0, 3), 27.0 * left, seed + k + 9)
