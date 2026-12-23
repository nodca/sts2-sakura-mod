extends Node2D
# Paints strokes afresh every frame: wipe(), any number of strokes and marks, done().
# The painter holds no clock and no state between frames; its owner decides what is where.

const QUILL := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/fly/quill.gdshader")
const FEATHER := preload("res://SakuraMod/images/vfx/fourth_act/common/feather.png")
const SMOKE := preload("res://SakuraMod/images/vfx/fourth_act/common/smoke.png")

# Points along a stroke; long or tightly curled ones need more.
var samples := 28
# What a stroke is made of: Fly's wind, Illusion's silk or Windy's breath (same uniforms).
var ink: Shader = QUILL
# Colours of the ink that differ from its defaults.
var tint: Dictionary[StringName, Color] = {}
var strokes: Array[MeshInstance2D] = []
var used := 0
var clock := 0.0
var marks: Array[Array] = []
var dust := Color(0.60, 0.74, 0.92)


func wipe(time: float):
	clock = time
	used = 0
	marks.clear()


func done():
	for i in range(used, strokes.size()):
		strokes[i].hide()
	queue_redraw()


func _draw():
	for mark in marks:
		draw_set_transform(mark[1], mark[2], mark[3])
		draw_texture(mark[0], -mark[0].get_size() * 0.5, mark[4])


func feather(at: Vector2, angle: float, size: float, alpha: float, roll := 1.0):
	if alpha > 0.01:
		marks.append([FEATHER, at, angle, Vector2(size, size * roll), Color(0.86, 0.97, 1.0, alpha)])


func puff(at: Vector2, size: float, alpha: float, angle := 0.0):
	if alpha > 0.01:
		marks.append([SMOKE, at, angle, Vector2(size, size * 0.62), Color(dust, alpha)])


# Paints the part of `path` between two shares of its length. `belly` is where the stroke is
# widest; `leading` is the side (+1 or -1) of the bright edge; `depth` (one value per path
# point) keeps only the part in front of 0 (`side` 1) or behind it (-1).
func stroke(path: PackedVector2Array, tail: float, head: float, half_width: float, alpha := 1.0, belly := 0.62,
		tail_fray := 0.5, side_fray := 0.0, leading := 1.0, depth := PackedFloat32Array(), side := 0.0):
	tail = clampf(tail, 0.0, 1.0)
	head = clampf(head, 0.0, 1.0)
	if path.size() < 2 or head - tail < 0.004 or alpha <= 0.01 or half_width < 0.3:
		return
	var points := PackedVector2Array()
	var alphas := PackedFloat32Array()
	for i in samples + 1:
		var s := lerpf(tail, head, float(i) / samples) * (path.size() - 1)
		var k := mini(floori(s), path.size() - 2)
		points.append(path[k].lerp(path[k + 1], s - k))
		alphas.append(1.0 if side == 0.0 else smoothstep(-0.05, 0.05, side * lerpf(depth[k], depth[k + 1], s - k)))
	var vertices := PackedVector2Array()
	var uvs := PackedVector2Array()
	var colors := PackedColorArray()
	for i in samples + 1:
		var u := float(i) / samples
		var normal := (points[mini(i + 1, samples)] - points[maxi(i - 1, 0)]).orthogonal().normalized()
		var wide := half_width * pow(sin(PI * 0.5 * (u / belly if u < belly else (1.0 - u) / (1.0 - belly))), 0.8)
		vertices.append(points[i] + normal * wide)
		vertices.append(points[i] - normal * wide)
		uvs.append(Vector2(u, 0.0))
		uvs.append(Vector2(u, 1.0))
		colors.append(Color(1, 1, 1, alphas[i]))
		colors.append(Color(1, 1, 1, alphas[i]))
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_TEX_UV] = uvs
	arrays[Mesh.ARRAY_COLOR] = colors
	var node := next()
	node.mesh.clear_surfaces()
	node.mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLE_STRIP, arrays)
	var paint: ShaderMaterial = node.material
	paint.set_shader_parameter("flow", clock)
	paint.set_shader_parameter("tail_fray", tail_fray)
	paint.set_shader_parameter("side_fray", side_fray)
	paint.set_shader_parameter("leading", 0.0 if leading > 0.0 else 1.0)
	paint.set_shader_parameter("alpha", alpha)


func next() -> MeshInstance2D:
	if used == strokes.size():
		var node := MeshInstance2D.new()
		node.mesh = ArrayMesh.new()
		node.material = ShaderMaterial.new()
		node.material.shader = ink
		node.material.set_shader_parameter("seed", fposmod(used * 0.618, 1.0))
		for part in tint:
			node.material.set_shader_parameter(part, tint[part])
		add_child(node)
		strokes.append(node)
	used += 1
	strokes[used - 1].show()
	return strokes[used - 1]


static func bend(a: Vector2, b: Vector2, c: Vector2, t: float) -> Vector2:
	return a.lerp(b, t).lerp(b.lerp(c, t), t)


# Rounds the corners off a path laid point by point.
static func smooth(path: PackedVector2Array, passes: int) -> PackedVector2Array:
	for pass_index in passes:
		var before := path.duplicate()
		for i in range(1, path.size() - 1):
			path[i] = before[i].lerp((before[i - 1] + before[i + 1]) * 0.5, 0.66)
	return path


static func curve(a: Vector2, b: Vector2, c: Vector2) -> PackedVector2Array:
	var points := PackedVector2Array()
	for i in 25:
		points.append(bend(a, b, c, i / 24.0))
	return points


# Rolls the end of a path up into a scroll. `side` is the way it turns.
static func scroll(path: PackedVector2Array, radius: float, side: float, turns := 1.15) -> PackedVector2Array:
	var points := path.duplicate()
	var last := points[-1]
	var heading := (last - points[-2]).normalized()
	var centre := last + heading.orthogonal() * -side * radius
	var from := last - centre
	var steps := ceili(turns * 16.0)
	for i in range(1, steps + 1):
		var t := float(i) / steps
		points.append(centre + from.rotated(side * t * turns * TAU) * (1.0 - 0.72 * t))
	return points


# A gust running along the ground from `at` and curling up at its end.
static func ground_gust(at: Vector2, reach: float, curl: float) -> PackedVector2Array:
	var points := PackedVector2Array()
	for i in 17:
		var t := i / 16.0
		points.append(at + Vector2(reach * 0.72 * t, -curl * 0.10 * sin(t * PI)))
	var side := signf(reach)
	var centre := points[16] + Vector2(0, -curl * 0.5)
	for i in range(1, 25):
		var turn := i / 24.0
		var radius := curl * 0.5 * (1.0 - 0.5 * turn)
		var angle := PI * 0.5 - turn * PI * 1.35
		points.append(centre + Vector2(side * cos(angle) * radius * 1.5, sin(angle) * radius))
	return points


# Two gusts to the left and the right of `at`, and the dust they push along. `t` is 0 to 1;
# with `melt` 1 they draw out thin instead of curling up short.
func sweep_ground(at: Vector2, t: float, reach: float, lean := 0.0, melt := 0.0):
	if t <= 0.0 or t >= 1.0:
		return
	var run := 1.0 - pow(1.0 - t, 2.2)
	for side in [-1.0, 1.0]:
		var far: float = reach * (1.0 - side * lean)
		for i in 2:
			var late := clampf(run * 1.25 - i * 0.16, 0.0, 1.0)
			var path := ground_gust(at + Vector2(0, -6 - i * 16), side * far * (1.0 - i * 0.3), far * (0.36 - i * 0.1))
			stroke(path, late * (1.25 - 0.35 * melt) - 0.42, late * 1.1,
				far * (0.040 - i * 0.012) * (1.0 - melt * smoothstep(0.35, 0.9, t)), 1.0 - smoothstep(0.7, 1.0, t),
				0.6, 0.6, 0.35, side)
		for i in 3:
			puff(at + Vector2(side * far * run * (0.35 + i * 0.22), -10 - 26 * t * i), 0.7 + run * (0.9 - i * 0.12),
				0.26 * (1.0 - t) * smoothstep(0.0, 0.1, t), i * 1.7)
