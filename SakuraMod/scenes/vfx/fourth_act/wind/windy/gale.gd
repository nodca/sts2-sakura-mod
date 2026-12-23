extends Node2D
# Windy's wind: two layers of ribbon, behind and before what they wind round, and the shapes
# her rig and her impact scenes share. A whirlwind that leaves her hands is the one that hits.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const BREATH := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/breath.gdshader")
const SQUASH := 0.24

var back := Brush.new()
var front := Brush.new()


func _init():
	for brush in [back, front]:
		brush.ink = BREATH
		brush.samples = 44
		brush.dust = Color(0.66, 0.84, 0.80)
		add_child(brush)


func wipe(time: float):
	back.wipe(time)
	front.wipe(time)


func done():
	back.done()
	front.done()


# A stroke that passes behind where `depth` is negative.
func wind(path: PackedVector2Array, depth: PackedFloat32Array, tail: float, head: float, half_width: float,
		alpha := 1.0, tail_fray := 0.5, leading := 1.0):
	back.stroke(path, tail, head, half_width * 0.8, alpha * 0.8, 0.6, tail_fray, 0.0, leading, depth, -1.0)
	front.stroke(path, tail, head, half_width, alpha, 0.6, tail_fray, 0.0, leading, depth, 1.0)


# A coil round an upright axis from `low` to `high`, `radius` a function of the share climbed.
func coil(at: Vector2, low: float, high: float, start: float, turns: float, radius: Callable,
		tail: float, head: float, half_width: float, alpha := 1.0, tail_fray := 0.5, squash := SQUASH):
	var path := PackedVector2Array()
	var depth := PackedFloat32Array()
	for k in 49:
		var s := k / 48.0
		var angle := start + s * turns * TAU
		var r: float = radius.call(s)
		path.append(at + Vector2(cos(angle) * r, -lerpf(low, high, s) + sin(angle) * r * squash))
		depth.append(sin(angle))
	wind(path, depth, tail, head, half_width, alpha, tail_fray)


# A whirlwind standing on `foot`. `spin` turns and lifts its bands; `size` grows it from the
# ground; `open` (0 to 1) tears it wide and lets go of it.
func whirl(foot: Vector2, spin: float, size: float, open := 0.0, lean := 0.0):
	if size <= 0.02 or open >= 1.0:
		return
	var tall := 580.0 * size * (1.0 + 0.2 * open)
	var gone := smoothstep(0.25, 1.0, open)
	var place := func(h: float) -> Vector2:
		return foot + Vector2(sin(h * 3.4 - spin * 2.4) * 34.0 * h + lean * h * h, -h * tall)
	var girth := func(h: float) -> float:
		return lerpf(34.0, 225.0, pow(h, 1.25)) * (0.45 + 0.55 * size) * (1.0 + 0.8 * open)
	# Bands of three sizes climb out of step; they thin out at the rim and are born again at the foot.
	for i in 17:
		var span := 0.16 + 0.07 * (i % 3)
		var low := fposmod(i * 0.382 + spin * (0.20 + 0.03 * (i % 3)), 1.0) * (1.0 + span) - span
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 33:
			var s := k / 32.0
			var h := clampf(low + s * span, 0.0, 1.0)
			var angle := i * i * 1.9 + spin * (6.5 + i % 2) + s * TAU * (0.62 + 0.13 * (i % 3))
			var r: float = girth.call(h)
			path.append(place.call(h) + Vector2(cos(angle) * r, sin(angle) * r * SQUASH))
			depth.append(sin(angle))
		wind(path, depth, maxf(-low / span, gone), minf((1.0 - low) / span, 1.0),
			lerpf(8.0, 27.0, clampf(low + 0.15, 0.0, 1.0)) * (0.5 + 0.5 * size) * (1.0 - 0.5 * open) * (1.0 - 0.45 * (i % 2)),
			1.0, 0.5)
	# Dust and short gusts chase round the foot.
	for i in 4:
		var angle := spin * 7.0 + i * TAU / 4.0
		var out := Vector2(cos(angle), sin(angle) * SQUASH)
		(front if sin(angle) > 0.0 else back).puff(foot + out * 90.0 * size + Vector2(0, -8), (0.9 + 0.2 * (i % 2)) * size, 0.24 * (1.0 - open), angle)
		var arc := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 17:
			var a := angle + k / 16.0 * 1.5
			arc.append(foot + Vector2(cos(a), sin(a) * SQUASH) * lerpf(170.0, 120.0, k / 16.0) * size)
			depth.append(sin(a))
		wind(arc, depth, gone, 1.0, 7.0 * size, 1.0, 0.7)


# Air drilled along `from`-`to`: four ribbons twisting round the line, from `tail` to `head`.
func drill(from: Vector2, to: Vector2, tail: float, head: float, spin: float, girth := 74.0, body := 1.0):
	var along := to - from
	var across := along.orthogonal().normalized()
	for i in 4:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 41:
			var s := lerpf(tail, head, k / 40.0)
			var nose := 1.0 - pow(k / 40.0, 5.0)
			var angle := i * TAU / 4.0 + s * along.length() / 66.0 - spin
			var r := girth * nose * (0.55 + 0.45 * sin(k / 40.0 * PI))
			path.append(from + along * s + across * cos(angle) * r + along.normalized() * sin(angle) * r * 0.3)
			depth.append(sin(angle))
		wind(path, depth, clampf(-tail / maxf(head - tail, 0.001), 0.0, 1.0), 1.0, (21.0 - 9.0 * (i % 2)) * body, 1.0, 0.6)


# Ribbons thrown out of a point, each rolling up as it slows.
func scatter(at: Vector2, t: float, angles: PackedFloat32Array, reach: float, half_width: float, curl := 34.0):
	if t <= 0.0 or t >= 1.0:
		return
	var run := 1.0 - pow(1.0 - t, 2.6)
	for i in angles.size():
		var way := Vector2.from_angle(angles[i])
		var side := 1.0 if way.x * (1.0 if i % 2 else -1.0) > 0.0 else -1.0
		var far := reach * (0.78 + 0.22 * absf(sin(i * 2.3 + 1.0)))
		var path := Brush.scroll(Brush.curve(at + way * 18.0, at + way * far * 0.6 + way.orthogonal() * side * far * 0.12, at + way * far),
			curl * (0.8 + 0.35 * (i % 2)), side)
		front.stroke(path, pow(t, 1.25) * 1.02, run * 1.05, half_width * (1.0 - 0.7 * smoothstep(0.4, 1.0, t)), 1.0, 0.42, 0.55, 0.0, side)


# Bright splinters of the blow itself.
func needles(at: Vector2, t: float, angles: PackedFloat32Array, reach: float, half_width := 6.0):
	if t <= 0.0 or t >= 1.0:
		return
	var run := 1.0 - pow(1.0 - t, 3.0)
	for i in angles.size():
		var way := Vector2.from_angle(angles[i])
		var far := reach * (0.8 + 0.3 * absf(sin(i * 3.1)))
		front.stroke(Brush.curve(at + way * 12, at + way * far * 0.5, at + way * far), run * 1.15 - 0.3 * (1.0 - t), run, half_width, 1.0, 0.7, 0.2)
