extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Shadow's own dark: flat black shapes with a violet sheen inside and a thin violet edge, no
# smoke, glow or rings. The rig and the impact scenes draw with the same functions, so what
# rises out of the floor before a hit is what strikes on it. Positions on a target are
# measured from the floor under it.

const VOID := Color(0.022, 0.014, 0.072)
const SHEEN := Color(0.20, 0.13, 0.45)
const EDGE := Color(0.58, 0.41, 0.98)
const PALE := Color(0.90, 0.83, 1.0)
# What a claw leaves behind it.
const WOUND := Color(0.36, 0.20, 0.80)
const TALONS := 4


# A dark shape along `path`, as wide on each side as `widths` says, open at its root and, for a
# piece of something longer, at its `cut` end. Without a `rim` its own colour smooths the edge.
func strip(path: PackedVector2Array, widths: PackedFloat32Array, rim := 2.2, sheen := 0.0, tone := VOID, cut := false):
	var last := path.size() - 1
	if last < 1 or fade <= 0.01:
		return
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	var triangles := PackedInt32Array()
	var left := PackedVector2Array()
	var right := PackedVector2Array()
	var gloss := PackedVector2Array()
	for i in last + 1:
		var way := path[maxi(i - 1, 0)].direction_to(path[mini(i + 1, last)])
		var side := way.orthogonal() * widths[i]
		left.append(path[i] + side)
		right.append(path[i] - side)
		points.append(left[i])
		points.append(right[i])
		colors.append(tone)
		colors.append(tone)
		if i < last:
			var k := i * 2
			triangles.append_array([k, k + 1, k + 2, k + 1, k + 3, k + 2])
		var s := i / float(last)
		if s > 0.12 and s < 0.72:
			gloss.append(path[i] + side * 0.42 * signf(sheen))
	solid(points, colors, triangles)
	if sheen != 0.0 and gloss.size() > 1:
		line(gloss, SHEEN, absf(sheen))
	var edge := EDGE if rim > 0.0 else tone
	if cut:
		line(left, edge, maxf(rim, 1.2), 0.92)
		line(right, edge, maxf(rim, 1.2), 0.92)
	else:
		right.reverse()
		left.append_array(right)
		line(left, edge, maxf(rim, 1.2), 0.92)


# Widths that swell from `root` to `belly` a third of the way along and run out to a point.
static func taper(count: int, root: float, belly: float) -> PackedFloat32Array:
	var widths := PackedFloat32Array()
	for i in count:
		var s := i / (count - 1.0)
		widths.append(lerpf(root, belly, smoothstep(0.0, 0.34, s)) * (1.0 if s < 0.34 else pow(1.0 - (s - 0.34) / 0.66, 0.8)))
	return widths


# The width of a stroke that is pointed at both ends.
static func lens(count: int, width: float) -> PackedFloat32Array:
	var widths := PackedFloat32Array()
	for i in count:
		widths.append(width * pow(sin(PI * i / (count - 1.0)), 0.8))
	return widths


static func bend(a: Vector2, b: Vector2, c: Vector2, count := 14) -> PackedVector2Array:
	var path := PackedVector2Array()
	for i in count:
		var s := i / (count - 1.0)
		path.append(a.lerp(b, s).lerp(b.lerp(c, s), s))
	return path


# A pool on the floor. Its edge never rests: it creeps, and puts out feelers and takes them back.
func pool(at: Vector2, reach: float, clock: float, feelers := 3, seed := 0.0):
	if reach < 6.0 or fade <= 0.01:
		return
	const SIDES := 96
	var points := PackedVector2Array([at])
	var colors := PackedColorArray([VOID])
	var triangles := PackedInt32Array()
	var far := PackedVector2Array()
	var near := PackedVector2Array()
	var inner := PackedVector2Array()
	for i in SIDES + 1:
		var a := PI + i * TAU / SIDES
		var r := 1.0 + 0.045 * sin(3.0 * a + clock * 0.9 + seed) + 0.035 * sin(5.0 * a - clock * 1.3 + seed * 2.0)
		for k in feelers:
			var where := seed + k * TAU / feelers + 0.35 * sin(clock * 0.31 + k)
			var off := angle_difference(a, where)
			r += 0.42 * pow(0.5 + 0.5 * sin(clock * 0.8 + k * 2.3 + seed), 2.0) * exp(-off * off / 0.030)
		var out := flat(Vector2.from_angle(a) * reach * r) * Vector2(1.0, 0.68)
		points.append(at + out)
		colors.append(VOID)
		if i < SIDES:
			triangles.append_array([0, i + 1, i + 2])
		if i <= SIDES / 2:
			far.append(at + out)
		if i >= SIDES / 2:
			near.append(at + out)
			if i > SIDES / 2 + 4 and i < SIDES - 4:
				inner.append(at + out * 0.80)
	solid(points, colors, triangles)
	line(far, EDGE, 1.4, 0.45)
	line(near, EDGE, 2.4, 0.85)
	line(inner, SHEEN, 3.0, 0.9)


# A hand's four talons from `wrist`, spread about `heading` and hooked towards `hook` (-1, 1).
func talons(wrist: Vector2, heading: float, length: float, hook: float, spread := 0.30, thick := 9.0):
	for i in TALONS:
		strip(talon(wrist, heading, length, hook, spread, i), taper(14, thick * 0.8, thick), 2.0, 3.0 * hook)


static func talon(wrist: Vector2, heading: float, length: float, hook: float, spread: float, i: int) -> PackedVector2Array:
	var off := (i - (TALONS - 1) * 0.5) * spread
	var long := length * (1.0 - 0.16 * absf(i - 1.2))
	var root := wrist + Vector2.from_angle(heading + PI * 0.5) * off * 44.0
	var knuckle := root + Vector2.from_angle(heading + off - hook * 0.42) * long * 0.56
	return bend(root, knuckle, root + Vector2.from_angle(heading + off + hook * 0.10) * long)


# Where a claw on the `side` of the target is at `u` of its upward rake: wrist and heading.
# It waits at 0 with only its talons out of the floor.
static func rake(side: float, u: float) -> Array:
	var from := Vector2(side * 122.0, 0.0)
	var over := Vector2(side * 262.0, -190.0)
	var to := Vector2(side * 74.0, -352.0)
	var wrist := from.lerp(over, u).lerp(over.lerp(to, u), u)
	return [wrist, -PI * 0.5 - side * lerpf(0.10, 1.75, u)]


const CLAW := 232.0


# The whole claw: an arm out of the floor and its talons. `out` is how much of it shows.
func claw(side: float, u: float, out := 1.0, body := 1.0, size := 1.0):
	if out <= 0.02 or body <= 0.02:
		return
	var at := rake(side, u)
	var wrist: Vector2 = at[0]
	var foot := Vector2(side * 118.0, 0.0)
	if u > 0.04:
		var elbow := Vector2(foot.x + side * 74.0 * u, wrist.y * 0.42)
		var arm := bend(foot, elbow, wrist, 18)
		var widths := PackedFloat32Array()
		for i in arm.size():
			widths.append(lerpf(24.0, 11.0, pow(i / 17.0, 0.5)) * body * size)
		strip(arm, widths, 2.3 * body, -3.4 * side)
		disc(wrist, 17.0 * body * size, VOID)
	talons(wrist, at[1], CLAW * size * out * lerpf(0.55, 1.0, minf(u * 4.0, 1.0)), -side, 0.34, 14.0 * body * size)


# The cuts a rake from `side` leaves across the body: side by side, drawn from the hip up to the
# far shoulder. `from` and `to` are how far along they start and end.
func cuts(side: float, from: float, to: float, width: float, count := TALONS):
	if to - from < 0.04 or width < 0.6:
		return
	var way := Vector2(-side * 0.70, -0.72).normalized()
	for i in count:
		var off := i - (count - 1) * 0.5
		var mid := Vector2(side * 6.0, -278.0) + way.orthogonal() * off * lerpf(47.0, 62.0, float(count < TALONS)) + way * (16.0 if i % 2 else -10.0)
		var half := way * (178.0 - 26.0 * absf(off))
		var whole := bend(mid - half, mid + way.orthogonal() * side * 46.0, mid + half, 25)
		var path := whole.slice(floori(from * 24.0), ceili(to * 24.0) + 1)
		if path.size() < 4:
			continue
		var broad := width * (1.0 - 0.14 * absf(off))
		strip(path, lens(path.size(), broad), 2.0, 0.0, VOID)
		strip(path.slice(1, -1), lens(path.size() - 2, broad * 0.52), 0.0, 0.0, WOUND)
		strip(path.slice(1, -1), lens(path.size() - 2, broad * 0.20), 0.0, 0.0, PALE)


# One half of a maw that stands in the floor and closes on what is between: `side` of it,
# `open` in radians from shut, `out` how much of it has risen.
const TEETH := 6


func jaw(side: float, length: float, open: float, out: float, body := 1.0):
	if out <= 0.03 or body <= 0.02:
		return
	const STEPS := 30
	var root := Vector2(side * lerpf(14.0, 46.0, minf(open * 2.5, 1.0)), 6.0)
	var long := length * out
	var lean := Transform2D(side * open, root)
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	var triangles := PackedInt32Array()
	var back := PackedVector2Array()
	var gum := PackedVector2Array()
	var gloss := PackedVector2Array()
	for i in STEPS + 1:
		var s := i / float(STEPS)
		var bow := sin(PI * pow(s, 0.90))
		var hollow := side * (74.0 * bow * minf(out, 1.0) + 3.0)
		var thick := (64.0 * pow(1.0 - s, 0.60) * (0.45 + 0.55 * bow) + 10.0 * (1.0 - s)) * body
		var y := -long * s
		gum.append(lean * Vector2(hollow, y))
		back.append(lean * Vector2(hollow + side * thick, y))
		points.append(gum[i])
		points.append(back[i])
		colors.append(VOID)
		colors.append(VOID)
		if i < STEPS:
			var k := i * 2
			triangles.append_array([k, k + 1, k + 2, k + 1, k + 3, k + 2])
		if s > 0.14 and s < 0.80:
			gloss.append(lean * Vector2(hollow + side * thick * 0.68, y))
	solid(points, colors, triangles)
	line(gloss, SHEEN, 6.0 * body)
	line(gloss.slice(gloss.size() / 2), EDGE, 2.0 * body, 0.7)
	line(gum, EDGE, 1.8, 0.8)
	back.append(gum[STEPS])
	line(back, EDGE, 2.8 * body, 0.95)
	# The two rows pass between one another.
	for i in TEETH:
		var s := 0.22 + (i + (0.5 if side > 0.0 else 0.0)) * 0.116
		if s > 0.92:
			continue
		var half := 0.046
		var a := gum[roundi((s - half) * STEPS)]
		var b := gum[roundi((s + half) * STEPS)]
		var reach := (30.0 + 66.0 * sin(PI * s)) * body * minf(out * 1.3, 1.0)
		var tip := a.lerp(b, 0.35) + lean.basis_xform(Vector2(-side, 0.22)) * reach
		face([a, b, tip], [VOID, VOID, SHEEN])
		line([a, tip, b], EDGE, 1.9, 0.95)


# A torn piece of the dark: a thin curved leaf.
func scrap(at: Vector2, size: float, angle: float):
	if size < 3.0:
		return
	var way := Vector2.from_angle(angle)
	strip(bend(at - way * size, at + way.orthogonal() * size * 0.38, at + way * size, 8), lens(8, size * 0.17), clampf(size * 0.07, 0.9, 1.8))


# Pieces torn loose at `at`: thrown out, then drawn upward and gone by thinning. `t` in seconds.
func scraps(at: Vector2, t: float, count: int, reach: float, size: float, from := -PI, to := 0.0, life := 0.6, seed := 0):
	if t <= 0.0 or t >= life:
		return
	for i in count:
		var r := absf(sin((i + seed) * 12.9898 + 4.1))
		var q := absf(sin((i + seed) * 78.233 + 1.7))
		var way := lerpf(from, to, (i + 0.5 + 0.7 * (r - 0.5)) / count)
		var run := 1.0 - exp(-6.0 * t)
		var p := at + Vector2.from_angle(way) * reach * (0.4 + 0.8 * q) * (0.22 + 0.78 * run) + Vector2(0, -190.0 * t * t * (0.5 + r))
		var left := 1.0 - smoothstep(life * (0.35 + 0.3 * r), life, t)
		scrap(p, size * (0.5 + 0.7 * r) * left, way + (3.0 * q - 1.5) * t * 3.0)


# Where the dark strikes: long thin thorns all round, for an instant.
func burst(at: Vector2, t: float, reach: float, count := 9, life := 0.2, seed := 0, hollow := 0.35):
	if t <= 0.0 or t >= life:
		return
	var k := t / life
	var tip := 1.0 - pow(1.0 - minf(k * 1.8, 1.0), 3.0)
	for i in count:
		var way := Vector2.from_angle((i + 0.35 * sin(i * 2.1 + seed)) * TAU / count + 0.3)
		var far := reach * (0.62 + 0.38 * absf(sin(i * 1.7 + seed)))
		var a := at + way * far * lerpf(hollow, 0.95, k * k)
		strip(bend(a, a.lerp(at + way * far * tip, 0.5), at + way * far * tip, 12), lens(12, 11.0 * (1.0 - k)), 1.9 * (1.0 - 0.5 * k))


# A tongue of black flame from `root` along `heading`, licking with `clock`.
func tongue(root: Vector2, heading: float, length: float, width: float, clock: float, curl := 0.0, seed := 0.0):
	if length < 34.0 or width < 1.0:
		return
	var path := PackedVector2Array([root])
	var way := heading
	const JOINTS := 16
	for i in JOINTS:
		var s := (i + 1.0) / JOINTS
		way = heading + curl * s + 0.85 * s * sin(s * 6.5 - clock * 10.0 + seed)
		path.append(path[i] + Vector2.from_angle(way) * length / JOINTS)
	strip(path, taper(JOINTS + 1, width * 0.7, width), 2.2, 3.0 * (1.0 if curl >= 0.0 else -1.0))
