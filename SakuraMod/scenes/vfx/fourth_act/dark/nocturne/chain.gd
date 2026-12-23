extends "res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/night.gd"
# Dark's star chain: links of flat silver with a star among every few. The rig lets it out of her
# hand along route() and lays it loosely round everyone in coil(); the impact scene draws the same
# coil() tight. Paths are points with a depth: what has none in front lies behind the body, unseen.

const STEP := 25.0
const STARRED := 6
const TURNS := 3
# Round a target, tight and slack: half the width of a loop, and how far its front hangs down.
const GIRTH := [104.0, 152.0]
const SAG := [17.0, 40.0]
const TOP := -104.0
const PITCH := 62.0
const CORNERS := 9

const BRIM := 2.2

# A link seen edge-on and one seen flat: its outlines, bare and grown by the ink, and its colours
# upright, turned over and as ink.
static var looks := [_look(14.0, 3.2, 3.2), _look(17.0, 8.5, 3.6)]
static var tones := [_tones(looks[0][0]), _tones(looks[1][0])]
static var corners := PackedInt32Array()


static func _look(half: float, high: float, thick: float) -> Array[PackedVector2Array]:
	var bare := _link(half, high, thick)
	var inked := bare.duplicate()
	for i in inked.size():
		inked[i] += inked[i].normalized() * BRIM * (1.0 if i < CORNERS * 2 else -0.5)
	return [bare, inked]


static func _tones(link: PackedVector2Array) -> Array[PackedColorArray]:
	var made: Array[PackedColorArray] = [PackedColorArray(), PackedColorArray(), PackedColorArray()]
	for p in link:
		var low := SILVER.lerp(VIOLET, 0.45)
		made[0].append(PALE if p.y < 0.5 else low)
		made[1].append(PALE if p.y > -0.5 else low)
		made[2].append(NIGHT)
	return made


# A link along x: an outer and an inner outline, one after the other.
static func _link(half: float, high: float, thick: float) -> PackedVector2Array:
	var points := PackedVector2Array()
	for inner in [0.0, thick]:
		for i in CORNERS * 2:
			var right := i < CORNERS
			var a := -PI * 0.5 + PI * (i if right else i - 1) / (CORNERS - 1.0)
			points.append(Vector2(half - high if right else high - half, 0) + Vector2.from_angle(a) * maxf(high - inner, 0.0))
	return points


# From her hand to where the coil begins. Slack, it creeps along low and winds as it goes.
static func route(from: Vector2, to: Vector2, slack: float, clock: float) -> PackedVector3Array:
	var path := PackedVector3Array()
	var aside := (to - from).orthogonal().normalized()
	for i in 49:
		var k := i / 48.0
		var hang := sin(PI * k)
		var at := from.lerp(to, k) + Vector2(0, 120.0 * hang * slack) + aside * sin(k * 13.0 - clock * 9.0) * 34.0 * hang * slack
		path.append(Vector3(at.x, at.y, 1.0))
	return path


static func coil(at: Vector2, slack: float) -> PackedVector3Array:
	var path := PackedVector3Array()
	var steps := TURNS * 32 - 16
	for i in steps + 1:
		var a := TAU * i / 32.0
		var turn := i / 32.0
		var x := cos(a) * lerpf(GIRTH[0] * lerpf(0.78, 1.18, turn / TURNS), GIRTH[1] * (1.0 + 0.07 * turn), slack)
		var tilt := x * 0.13 * (1.0 if int(turn + 0.25) % 2 else -1.0)
		path.append(Vector3(at.x + x, at.y + TOP + PITCH * turn + sin(a) * lerpf(SAG[0], SAG[1], slack) + tilt, sin(a) + 0.02))
	return path


static func length(path: PackedVector3Array) -> float:
	var sum := 0.0
	for i in path.size() - 1:
		sum += _flat(path[i]).distance_to(_flat(path[i + 1]))
	return sum


static func _flat(p: Vector3) -> Vector2:
	return Vector2(p.x, p.y)


# Links from `head` back along the path to its start. `gone` lets them go one by one, each as a star.
func lay(path: PackedVector3Array, head: float, gone := 0.0):
	var places: Array[Transform2D] = []
	var kinds: Array[int] = []
	var run := 0.0
	var next := fposmod(head, STEP)
	for i in path.size() - 1:
		var a := _flat(path[i])
		var b := _flat(path[i + 1])
		var long_ := a.distance_to(b)
		while next <= minf(run + long_, head + 0.01):
			var k := roundi((head - next) / STEP)
			var at := a.lerp(b, (next - run) / maxf(long_, 0.001))
			next += STEP
			if lerpf(path[i].z, path[i + 1].z, 0.5) <= 0.0:
				continue
			var late := 0.55 * chance(k, 9.0)
			var left := 1.0 - smoothstep(late, late + 0.3, gone)
			if gone > late:
				star(at, 24.0 * sin(PI * clampf((gone - late) / 0.45, 0.0, 1.0)), gone * 3.0)
			if left <= 0.02:
				continue
			places.append(Transform2D((b - a).angle(), Vector2.ONE * left, 0.0, at))
			kinds.append(k)
		run += long_
	_links(places, kinds, true)
	_links(places, kinds, false)
	for i in places.size():
		if kinds[i] % STARRED == 0:
			star(places[i].origin, 17.0 * places[i].get_scale().x, PI * 0.25)


# One call for all of them, first their ink and then the metal. The outlines, colours and corners of
# a link are made once and only moved: there can be hundreds in a room of four.
func _links(places: Array[Transform2D], kinds: Array[int], dark: bool):
	if places.is_empty():
		return
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	for i in places.size():
		# Lit from above, whichever way it runs.
		var look := 2 if dark else int(places[i].x.x < 0.0)
		points.append_array(places[i] * (looks[kinds[i] % 2][int(dark)]))
		colors.append_array(tones[kinds[i] % 2][look])
	while corners.size() < places.size() * CORNERS * 12:
		var base := corners.size() / 3 # Six corners a quad, two points: thrice as many.
		var count := CORNERS * 2
		for j in count:
			var n := (j + 1) % count
			corners.append_array([base + j, base + n, base + count + j, base + n, base + count + n, base + count + j])
	shapes.append([corners.slice(0, places.size() * CORNERS * 12), points, colors])


# Her star and moon as a lock. Open, the star stands off the moon's mouth; `shut` turns it home.
func lock(at: Vector2, size: float, shut: float):
	if size < 2.0:
		return
	var turn := lerpf(-2.4, 0.0, shut)
	disc(at, size * 1.12, NIGHT)
	crescent(at, size, PI + turn, 2.2, 0.5)
	star(at + Vector2.from_angle(turn) * size * lerpf(1.5, 0.22, shut), size * 0.85, turn)
