extends Node2D
# Shafts of sunlight. They do not paint over what they fall on but light it through
# (reveal.gdshader), so each needs the screen as it was drawn so far.

const STEPS := 10

var room := BackBufferCopy.new()
var light := Node2D.new()
var strips: Array[Array] = []
# Triangles of the light on the floor, each with its UVs and power.
var pools: Array[Array] = []


func _init():
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(room)
	light.material = ShaderMaterial.new()
	light.material.shader = preload("reveal.gdshader")
	light.draw.connect(_paint)
	add_child(light)


func wipe():
	strips.clear()
	pools.clear()


func done():
	visible = not (strips.is_empty() and pools.is_empty())
	light.queue_redraw()


# From `from` down to `to`, `run` of the way (0 to 1). `power` 1 burns all but the lines away.
func shaft(from: Vector2, to: Vector2, thin: float, wide: float, power: float, run := 1.0):
	if run <= 0.0 or power <= 0.01 or wide < 0.5:
		return
	var points := PackedVector2Array()
	var uvs := PackedVector2Array()
	# The foot is cut level, as the floor cuts it.
	var level := Vector2.RIGHT
	var head := from.direction_to(to).orthogonal()
	if head.x < 0.0:
		head = -head
	for i in STEPS + 1:
		var s := run * i / STEPS
		var half := head.lerp(level, s * s).normalized() * lerpf(thin, wide, s)
		var at := from.lerp(to, s)
		points.append_array([at - half, at + half])
		uvs.append_array([Vector2(-1.0, s), Vector2(1.0, s)])
	strips.append([points, uvs, power])


# What comes through the slits of a parted cloud (nimbus.gdshader) hung at `from`, down to `to`.
func through(from: Vector2, to: Vector2, run: float, power: float, clock: float):
	# Where each slit is and how wide, up in the cloud and down on the floor.
	for slit in [[-61.0, 13.0, -150.0, 32.0, 0.8], [3.0, 24.0, -18.0, 74.0, 1.0], [70.0, 10.0, 128.0, 26.0, 0.7]]:
		var sway := 1.0 + 0.10 * sin(clock * 5.0 + slit[0])
		shaft(from + Vector2(slit[0], 0), to + Vector2(slit[2], 14.0), slit[1], slit[3] * sway, power * slit[4], run)


# A round of light on the floor, strongest in the middle.
func pool(at: Vector2, radius: float, squash: float, power: float):
	if radius < 2.0 or power <= 0.01:
		return
	for i in 32:
		var a := at + Vector2.from_angle(i * TAU / 32.0) * radius * Vector2(1.0, squash)
		var b := at + Vector2.from_angle((i + 1) * TAU / 32.0) * radius * Vector2(1.0, squash)
		pools.append([[at, a, b], [Vector2(0, 0.5), Vector2(0, 0.5), Vector2(0, 0.5)], power])


func _paint():
	for part in pools:
		var color := Color(1, 1, 1, part[2])
		light.draw_primitive(part[0], [color, Color(1, 1, 1, 0), Color(1, 1, 1, 0)], part[1])
	for strip in strips:
		var points: PackedVector2Array = strip[0]
		var uvs: PackedVector2Array = strip[1]
		var color := Color(1, 1, 1, strip[2])
		for i in STEPS:
			var k := i * 2
			for corner in [[k, k + 1, k + 2], [k + 1, k + 3, k + 2]]:
				light.draw_primitive([points[corner[0]], points[corner[1]], points[corner[2]]], [color, color, color],
						[uvs[corner[0]], uvs[corner[1]], uvs[corner[2]]])
