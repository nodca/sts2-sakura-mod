extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# Freeze's ice: flat facets, a broken white glint and a thin ink line.
# Her rig and her impact scenes draw with the same functions, so what leaves her is what lands.


# A crystal standing on `foot`, leaning `lean` from upright. `kink` moves its point sideways.
func prism(foot: Vector2, lean: float, length: float, half_width: float, kink := 0.3):
	if length < 5.0 or half_width < 1.5 or fade <= 0.01:
		return
	var axis := up(lean)
	var side := lit(axis) * half_width
	var ridge := foot - side * 0.12
	var bend := foot + axis * length * 0.63 - side * 0.05
	var bright := foot + axis * length * 0.58 + side
	var shade := foot + axis * length * 0.70 - side
	var tip := foot + axis * length + side * kink
	face([foot + side, ridge, bend, bright], [MID, MID, LIGHT, LIGHT])
	face([ridge, foot - side, shade, bend], [DEEP, DEEP, MID, DEEP.lerp(MID, 0.55)])
	face([bright, bend, tip], [Color.WHITE, LIGHT, Color.WHITE])
	face([bend, shade, tip], [MID, MID, LIGHT])
	line([ridge, bend, tip], LIGHT, 1.5, 0.7)
	var edge := foot + side * 0.74
	line([edge + axis * length * 0.20, edge + axis * length * 0.40], Color.WHITE, maxf(1.6, half_width * 0.13))
	line([edge + axis * length * 0.45, edge + axis * length * 0.51], Color.WHITE, maxf(1.6, half_width * 0.13))
	ink([foot + side, bright, tip, shade, foot - side])


# A crystal in flight: `tip` leads, `heading` is the way it flies.
func lance(tip: Vector2, heading: Vector2, length: float, half_width: float):
	if length < 5.0 or half_width < 1.5 or fade <= 0.01:
		return
	var back := -heading
	var side := lit(back) * half_width
	var bright := tip + back * length * 0.30 + side
	var bend := tip + back * length * 0.34 - side * 0.05
	var shade := tip + back * length * 0.25 - side
	var end := tip + back * length
	face([tip, bright, bend], [Color.WHITE, Color.WHITE, LIGHT])
	face([tip, bend, shade], [LIGHT, MID, MID])
	face([bright, end, bend], [LIGHT, MID, LIGHT])
	face([bend, end, shade], [DEEP.lerp(MID, 0.55), DEEP, DEEP])
	line([tip, bend, end], LIGHT, 1.5, 0.7)
	line([bright.lerp(end, 0.12) - side * 0.22, bright.lerp(end, 0.42) - side * 0.18], Color.WHITE, maxf(1.6, half_width * 0.13))
	ink([tip, bright, end, shade])


# A broken piece.
func shard(at: Vector2, size: float, angle: float, seed := 0):
	if size < 2.0 or fade <= 0.01:
		return
	var points: Array[Vector2] = []
	for i in 4:
		var reach: float = [1.0, 0.42, 0.8, 0.5][i] * (0.85 + 0.3 * absf(sin(seed * 2.7 + i * 1.9)))
		points.append(at + Vector2.from_angle(angle + i * PI * 0.5 + 0.25 * sin(seed + i)) * size * reach)
	face([points[0], points[1], points[2]], [Color.WHITE, LIGHT, LIGHT])
	face([points[0], points[2], points[3]], [MID, DEEP, MID])
	ink(PackedVector2Array(points), clampf(size * 0.07, 1.0, 2.2))


# Pieces thrown from `at`, falling under their own weight. `t` in seconds, `life` their span.
func debris(at: Vector2, t: float, count: int, reach: float, size: float, from := -PI, to := 0.0, floor_y := INF, life := 0.75, seed := 0):
	if t <= 0.0 or t >= life:
		return
	var kept := fade
	for i in count:
		var r := absf(sin((i + seed) * 12.9898 + 4.1))
		var q := absf(sin((i + seed) * 78.233 + 1.7))
		var way := Vector2.from_angle(lerpf(from, to, (i + 0.5 + 0.7 * (r - 0.5)) / count))
		var run := 1.0 - exp(-5.0 * t)
		var p := at + way * reach * (0.45 + 0.75 * q) * run + Vector2(0, 760.0 * t * t)
		if p.y > floor_y:
			p.y = floor_y - 12.0 * absf(sin((p.y - floor_y) * 0.02)) * exp(-3.0 * t)
		fade = kept * (1.0 - smoothstep(life * (0.55 + 0.25 * r), life, t))
		shard(p, size * (0.45 + 0.75 * r), i * 2.4 + t * (9.0 * r - 4.5) * (1.0 - 0.6 * run), i + seed)
	fade = kept


# A sheet of hoarfrost creeping over the floor from `at`, seen at the floor's slant: a jagged
# edge, a feather in every point of it.
func hoar(at: Vector2, reach: float, grow := 1.0, arms := 9, seed := 0, alpha := 0.75):
	if grow <= 0.02 or reach < 8.0 or alpha * fade <= 0.01:
		return
	var rim := PackedVector2Array()
	for i in arms:
		var out := Vector2.from_angle((i + 0.3 * sin(i * 2.3 + seed)) * TAU / arms) * reach * grow * (0.72 + 0.28 * absf(sin(i * 1.7 + seed)))
		rim.append(at + flat(out))
		rim.append(at + flat(out.rotated(PI / arms) * 0.62))
	for i in rim.size():
		var near := rim[(i + 1) % rim.size()]
		face([at, rim[i], near], [Color(MID, alpha * 0.34), Color(MID, alpha * 0.62), Color(MID, alpha * 0.62)])
		# The far edge catches the light.
		line([rim[i], near], LIGHT, 2.4 if near.y > at.y else 1.6, alpha)
	for i in arms:
		var out := rim[i * 2] - at
		line([at + out * 0.45, at + out * 0.92], LIGHT, 1.8, alpha * 0.8)
		var barb := (out / Vector2(1.0, SLANT)).normalized() * reach * grow * 0.13
		for turn in [-0.8, 0.8]:
			line([at + out * 0.62, at + out * 0.62 + flat(barb.rotated(turn))], LIGHT, 1.5, alpha * 0.8)
