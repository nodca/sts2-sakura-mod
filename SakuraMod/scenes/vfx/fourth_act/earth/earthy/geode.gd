extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Earthy's stone: amber rock and crystal in flat facets, split by gold. It is drawn to match
# the meshes her own clips bring (Orogeny.glb), and the rig and the impact scenes share it, so
# the stone that leaves her is the stone that lands. On a target, positions are measured from
# the floor under it unless a scene says otherwise.

const TONES := [Color(0.25, 0.12, 0.11), Color(0.41, 0.22, 0.15), Color(0.59, 0.34, 0.19), Color(0.80, 0.54, 0.27), Color(0.98, 0.81, 0.45)]
const RIM := Color(0.15, 0.07, 0.08)
const RIFT := Color(0.12, 0.06, 0.08)
const EMBER := Color(0.66, 0.31, 0.10)
const GOLD := Color(1.0, 0.77, 0.27)
const GLOW := Color(1.0, 0.97, 0.78)
const SUN := Vector3(-0.50, -0.62, 0.60)

# A twenty-sided stone, knocked out of true by its seed.
const PHI := 1.618
const KNOBS := [Vector3(-1, PHI, 0), Vector3(1, PHI, 0), Vector3(-1, -PHI, 0), Vector3(1, -PHI, 0),
	Vector3(0, -1, PHI), Vector3(0, 1, PHI), Vector3(0, -1, -PHI), Vector3(0, 1, -PHI),
	Vector3(PHI, 0, -1), Vector3(PHI, 0, 1), Vector3(-PHI, 0, -1), Vector3(-PHI, 0, 1)]
const SIDES := [[0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11], [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8],
	[3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9], [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1]]


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


static func tone(light: float) -> Color:
	return TONES[clampi(floori((light * 0.5 + 0.5) * 5.0), 0, 4)]


func gem(at: Vector2, radius: float, spin: Vector3, seed := 0, heat := 1.0):
	if radius < 4.0:
		return
	var turn := Basis.from_euler(spin)
	var points: Array[Vector3] = []
	for i in KNOBS.size():
		var knob: Vector3 = KNOBS[i]
		points.append(turn * (knob * Vector3(1.0, 0.86, 0.92) / 1.9 * lerpf(0.80, 1.16, chance(i, seed + 0.5))) * radius)
	# Every edge with how many of its two sides face us: one means it is the outline.
	var edges: Dictionary[Vector2i, int] = {}
	for side: Array in SIDES:
		var a := points[side[0]]
		var b := points[side[1]]
		var c := points[side[2]]
		var out := (b - a).cross(c - a).normalized()
		if out.dot(a + b + c) < 0.0:
			out = -out
		if out.z <= 0.0:
			continue
		var color := tone(out.dot(SUN) * 1.45 - 0.62)
		face([at + Vector2(a.x, a.y), at + Vector2(b.x, b.y), at + Vector2(c.x, c.y)], [color, color, color])
		for k in 3:
			var i: int = side[k]
			var j: int = side[(k + 1) % 3]
			var edge := Vector2i(mini(i, j), maxi(i, j))
			edges[edge] = edges.get(edge, 0) + 1
	for edge in edges:
		var ends := PackedVector2Array([at + Vector2(points[edge.x].x, points[edge.x].y), at + Vector2(points[edge.y].x, points[edge.y].y)])
		if edges[edge] == 1:
			line(ends, RIM, clampf(radius * 0.06, 1.2, 2.6))
		elif radius > 14.0 and chance(edge.x * 13 + edge.y, seed + 2.0) < 0.5:
			# Gold shows in some of its seams.
			line(ends, EMBER.lerp(GOLD, heat), clampf(radius * 0.055, 1.2, 2.8))


# A six-sided crystal standing in the floor at `foot`.
func crystal(foot: Vector2, lean: float, length: float, half: float, seed := 0, heat := 0.0):
	if length < 7.0 or half < 2.0:
		return
	var axis := up(lean)
	var right := Vector2.from_angle(lean)
	var turn := chance(seed, 1.7) * PI / 3.0
	var tip := foot + axis * length + right * half * 0.7 * (chance(seed, 3.1) - 0.5)
	var low: Array[Vector2] = []
	var high: Array[Vector2] = []
	for i in 7:
		var a := turn + i * PI / 3.0
		var out := right * cos(a) * half + Vector2(0, sin(a) * half * 0.26)
		low.append(foot + out * 1.05)
		high.append(foot + axis * length * (0.60 + 0.16 * chance(i % 6, seed + 4.0)) + out * 0.94)
	var outline := PackedVector2Array()
	for i in range(5, -1, -1):
		var mid := turn + (i + 0.5) * PI / 3.0
		if sin(mid) <= 0.0:
			continue
		var light := -cos(mid + lean) * 0.72 + sin(mid) * 0.12
		var body := tone(light - 0.12)
		var root := body.lerp(TONES[0], 0.45)
		face([low[i], low[i + 1], high[i + 1], high[i]], [root, root, body, body])
		var cap := tone(light + 0.42)
		face([high[i], high[i + 1], tip], [cap, cap, cap])
		line([high[i], high[i + 1]], RIM, 1.1, 0.45)
		if outline.is_empty():
			outline.append_array([low[i + 1], high[i + 1]])
		else:
			line([low[i + 1], high[i + 1], tip], RIM, 1.1, 0.45)
		outline.append(high[i])
		outline.append(low[i])
	if outline.size() >= 4:
		line([outline[0], outline[1], tip, outline[outline.size() - 2], outline[outline.size() - 1]], RIM, clampf(half * 0.10, 1.3, 2.6))
	if heat > 0.02 and half > 9.0:
		var crack := PackedVector2Array()
		for i in 6:
			crack.append(foot + axis * length * (0.02 + 0.115 * i) + right * half * 0.62 * (chance(i, seed + 6.0) - 0.45))
		line(crack, EMBER.lerp(GOLD, heat), clampf(half * 0.13, 1.4, 3.6), minf(heat * 2.0, 1.0))


func chip(at: Vector2, size: float, angle: float, seed := 0):
	if size < 2.0:
		return
	var points := PackedVector2Array()
	for i in 4:
		points.append(at + Vector2.from_angle(angle + i * PI * 0.5) * size * [1.0, 0.55, 0.8, 0.5][i] * (0.8 + 0.4 * chance(i, seed + 1.0)))
	var near: Color = TONES[2 + seed % 3]
	var far: Color = TONES[seed % 3]
	face([points[0], points[1], points[2]], [near, near, near])
	face([points[0], points[2], points[3]], [far, far, far])
	points.append(points[0])
	line(points, RIM, 1.3)


# Where something thrown from `from` is after `t` seconds, and since when it has been falling:
# it stays where it meets the floor.
static func thrown(from: Vector2, speed: Vector2, t: float, floor_y: float) -> Vector3:
	var landed := (-speed.y + sqrt(speed.y * speed.y + 4.0 * 1050.0 * maxf(floor_y - from.y, 0.0))) / 2100.0
	var fell := minf(t, landed)
	return Vector3(from.x + speed.x * fell, from.y + speed.y * fell + 1050.0 * fell * fell, fell)


# Stone thrown from `at`, big pieces first. `t` in seconds; it comes to rest at `floor_y` and is
# gone by shrinking.
func rubble(at: Vector2, t: float, count: int, speed: float, size: float, life := 0.9, seed := 0, spread := Vector2(40, 10), stones := 0, floor_y := 14.0):
	if t <= 0.0 or t >= life:
		return
	for i in count:
		var way := Vector2.from_angle(lerpf(-PI * 1.08, PI * 0.08, (i + chance(i, seed + 0.2)) / count))
		var flight := thrown(at + spread * Vector2(way.x, chance(i, seed + 5.0) - 0.5), way * speed * (0.45 + 0.75 * chance(i, seed + 1.1)), t, floor_y + 26.0 * chance(i, seed + 6.0))
		var p := Vector2(flight.x, flight.y)
		var fell := flight.z
		var left := 1.0 - smoothstep(life * 0.6, life, t)
		var big := size * (0.45 + 0.7 * chance(i, seed + 2.3)) * left
		if i < stones:
			gem(p, big * 1.7, Vector3(i + fell * 7.0, i * 2.0 + fell * 5.0, fell * 4.0), seed + i)
		else:
			chip(p, big, i + fell * (9.0 if i % 2 else -9.0), seed + i)


# Leaves of gold that hang in the air and wink as they turn.
func flakes(at: Vector2, t: float, count: int, reach: float, size: float, life := 0.8, seed := 0):
	if t <= 0.0 or t >= life:
		return
	for i in count:
		var way := Vector2.from_angle((i + chance(i, seed)) * TAU / count)
		var p := at + way * reach * (0.3 + 0.8 * chance(i, seed + 1.0)) * (1.0 - exp(-6.0 * t)) + Vector2(0, 60.0 * t * t)
		flake(p, size * (0.6 + 0.6 * chance(i, seed + 2.0)) * (1.0 - smoothstep(life * 0.5, life, t)), way.angle() + t * 3.0, cos(t * 13.0 + i * 1.7))


func flake(at: Vector2, size: float, angle: float, turn := 1.0):
	if size < 1.5:
		return
	var way := Vector2.from_angle(angle) * size
	var side := way.orthogonal() * 0.34 * maxf(absf(turn), 0.12)
	var color := GLOW if turn > 0.0 else GOLD
	face([at - way, at + side, at + way], [color, color, color])
	face([at - way, at - side, at + way], [GOLD, GOLD, GOLD] if turn > 0.0 else [EMBER, EMBER, EMBER])


# The four-pointed flash her clips strike with.
func flare(at: Vector2, size: float, angle := 0.0):
	if size < 3.0:
		return
	for pass_ in 2:
		var color := GOLD if pass_ == 0 else GLOW
		var big := size * (1.0 if pass_ == 0 else 0.72)
		for i in 4:
			var out := Vector2.from_angle(angle + i * PI * 0.5) * big * (1.0 if i % 2 else 0.66)
			var waist := out.normalized().orthogonal() * big * (0.13 if pass_ == 0 else 0.09)
			face([at - waist, at + out, at + waist], [color, color, color])


# Gold struck outward all round, for an instant.
func rays(at: Vector2, t: float, reach: float, count := 9, life := 0.18, seed := 0, squash := 1.0):
	if t <= 0.0 or t >= life:
		return
	var k := t / life
	for i in count:
		var way := Vector2.from_angle((i + 0.5 * chance(i, seed)) * TAU / count) * Vector2(1.0, squash)
		var far := reach * (0.55 + 0.45 * chance(i, seed + 1.0))
		var a := at + way * far * lerpf(0.30, 0.96, k * k)
		var b := at + way * far * (1.0 - pow(1.0 - minf(k * 1.8, 1.0), 3.0))
		var waist := way.orthogonal().normalized() * 5.5 * (1.0 - k)
		var mid := a.lerp(b, 0.35)
		face([a, mid + waist, b, mid - waist], [GOLD, GLOW, GOLD, GLOW])


# A crooked line along the floor.
static func crooked(from: Vector2, to: Vector2, seed: int, jag := 15.0, pitch := 36.0) -> PackedVector2Array:
	var count := maxi(3, roundi(from.distance_to(to) / pitch))
	var path := PackedVector2Array()
	for i in count + 1:
		var s := (i + (0.0 if i == 0 or i == count else 0.55 * (chance(i, seed + 0.9) - 0.5))) / count
		var off := 0.0 if i == 0 or i == count else (chance(i, seed) - 0.5) * 2.0 * jag
		path.append(from.lerp(to, s) + Vector2(0, off))
	return path


# The floor split along `path` as far as `head` (0..1), gold within: `heat` 1 is fresh, and it
# cools to ember and closes at 0. `limbs` side cracks follow behind the head.
func rift(path: PackedVector2Array, head: float, width: float, heat: float, seed := 0, limbs := 1.0):
	if head <= 0.02 or heat <= 0.02:
		return
	var last := path.size() - 1
	var run := head * last
	var points := path.slice(0, floori(run) + 1)
	if run < last:
		points.append(path[floori(run)].lerp(path[floori(run) + 1], run - floorf(run)))
	split(points, width, heat)
	if limbs <= 0.0:
		return
	for i in range(1, last):
		if chance(i, seed + 7.0) < 0.35:
			continue
		var out := clampf((run - i) / 2.5, 0.0, 1.0)
		if out <= 0.05:
			continue
		var way := path[i - 1].direction_to(path[i])
		var lean := (0.55 + 0.5 * chance(i, seed + 8.0)) * (1.0 if i % 2 else -1.0)
		var long := (38.0 + 62.0 * chance(i, seed + 9.0)) * limbs * out
		var elbow := path[i] + way.rotated(lean) * Vector2(1.0, 0.42) * long * 0.55
		split([path[i], elbow, elbow + way.rotated(lean * 0.4) * Vector2(1.0, 0.42) * long * 0.5], width * 0.55, heat)


func split(points: PackedVector2Array, width: float, heat: float):
	if points.size() < 2:
		return
	# Open early, closing late.
	var open := width * minf(heat * 2.2, 1.0)
	ribbon(points, open * 1.75, RIFT)
	ribbon(points, open, EMBER.lerp(GOLD, minf(heat * 1.4, 1.0)))
	if heat > 0.35:
		ribbon(points, open * 0.45 * smoothstep(0.35, 0.8, heat), GLOW)


# A line that starts thin and runs out to a point.
func ribbon(path: PackedVector2Array, width: float, color: Color):
	if width < 0.7:
		return
	var last := path.size() - 1
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	var triangles := PackedInt32Array()
	for i in last + 1:
		var way := path[maxi(i - 1, 0)].direction_to(path[mini(i + 1, last)])
		var half := way.orthogonal() * width * 0.5 * (1.0 if last > 2 and i < last - 1 else 1.0 - 0.95 * i / float(last)) * (0.75 + 0.5 * chance(i, 0.6)) * (0.25 if i == 0 and last > 2 else 1.0)
		points.append_array([path[i] + half, path[i] - half])
		colors.append_array([color, color])
		if i < last:
			var k := i * 2
			triangles.append_array([k, k + 1, k + 2, k + 1, k + 3, k + 2])
	solid(points, colors, triangles)


# How far out of the floor something is that bursts up at `start` and goes back at `end`.
static func risen(t: float, start: float, end: float, rise := 0.09, sink := 0.30) -> float:
	var k := clampf((t - start) / rise, 0.0, 1.0)
	var grown := 1.0 + 2.2 * pow(k - 1.0, 3.0) + 1.2 * pow(k - 1.0, 2.0)
	return maxf(grown, 0.0) * (1.0 - smoothstep(end, end + sink, t))
