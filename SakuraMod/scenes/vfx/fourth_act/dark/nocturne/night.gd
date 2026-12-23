extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Dark's own light, in flat silver: gleams of stars and the threads between them.

const PALE := Color(0.94, 0.94, 1.0)
const SILVER := Color(0.68, 0.66, 0.92)
const VIOLET := Color(0.45, 0.33, 0.86)
const NIGHT := Color(0.055, 0.035, 0.15)

# What stars are drawn in: their middle and their points.
var core := PALE
var points := SILVER


func tint(middle: Color, tips: Color):
	core = middle
	points = tips


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


# A four-pointed star.
func star(at: Vector2, size: float, angle := 0.0):
	if size < 1.2:
		return
	for i in 4:
		var out := Vector2.from_angle(angle + i * PI * 0.5) * size * (1.0 if i % 2 else 0.62)
		var waist := out.normalized().orthogonal() * maxf(size * 0.085, 0.8)
		face([at - waist, at + out, at + waist], [core, points, core])


# A thread of light that narrows to both ends.
func thread(a: Vector2, b: Vector2, width: float):
	if a.distance_to(b) < 2.0:
		return
	var side := (b - a).orthogonal().normalized() * width
	face([a, a.lerp(b, 0.7) + side, b, a.lerp(b, 0.7) - side], [VIOLET, PALE, PALE, PALE])


# Stars that leave `rim` of a circle and wink out by shrinking.
func scatter(at: Vector2, t: float, count: int, rim: float, far: float, size: float, life: float, seed := 0):
	if t <= 0.0:
		return
	for i in count:
		var own := life * (0.55 + 0.45 * chance(i, seed + 3.0))
		if t >= own:
			continue
		var k := t / own
		var way := Vector2.from_angle(TAU * (i + chance(i, seed + 1.0)) / count)
		var out := rim * lerpf(0.82, 1.04, chance(i, seed + 2.0)) + far * (0.3 + 0.7 * chance(i, seed + 4.0)) * (1.0 - pow(1.0 - k, 3.0))
		star(at + way * out + Vector2(0, 46.0 * k * k), size * (0.45 + 0.75 * chance(i, seed + 5.0)) * sin(PI * pow(k, 0.4)),
				0.5 * chance(i, seed + 6.0) + t * 1.5)


# Stars drawn in to `at` along a turning arm; `k` runs from 0 to 1.
func gather(at: Vector2, k: float, count: int, from: float, size: float, seed := 0):
	for i in count:
		var late := 0.5 * chance(i, seed + 1.0)
		var own := clampf((k - late) / 0.5, 0.0, 1.0)
		if own <= 0.0 or own >= 1.0:
			continue
		var out := from * (0.55 + 0.45 * chance(i, seed + 2.0)) * (1.0 - own * own)
		var turn := TAU * chance(i, seed + 3.0) + 1.6 * own
		star(at + Vector2.from_angle(turn) * out, size * (0.5 + 0.6 * chance(i, seed + 4.0)) * sin(PI * own), turn)


# A crescent whose back is turned to `angle`: a pale edge, a violet hollow and thin ink. `sweep` is
# half its length in radians and `thick` its widest part, as a share of the radius.
func crescent(at: Vector2, radius: float, angle: float, sweep := 1.25, thick := 0.34):
	if radius < 2.0:
		return
	const CUTS := 20
	var rings := [[], [], [], [], [], []]
	for i in CUTS + 1:
		var t := i * 2.0 / CUTS - 1.0
		var way := Vector2.from_angle(angle + t * sweep)
		var wide := thick * radius * pow(1.0 - t * t, 0.8)
		var brim := 2.6 * minf(1.0, radius / 40.0)
		for ring in 6:
			var depth: float = [-brim, wide + brim, 0.0, wide * 0.42, wide * 0.42, wide][ring]
			rings[ring].append(at + way * (radius - depth))
	for band in [[0, NIGHT, NIGHT], [2, PALE, PALE], [4, SILVER, VIOLET]]:
		var points := PackedVector2Array(rings[band[0]] + rings[band[0] + 1])
		var colors := PackedColorArray()
		var triangles := PackedInt32Array()
		for i in points.size():
			colors.append(band[1] if i <= CUTS else band[2])
		for i in CUTS:
			triangles.append_array([i, i + 1, i + CUTS + 1, i + 1, i + CUTS + 2, i + CUTS + 1])
		solid(points, colors, triangles)
