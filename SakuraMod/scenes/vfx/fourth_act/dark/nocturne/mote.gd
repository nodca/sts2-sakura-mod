extends Node2D
# Micro Light on its way to Dark. The root is flown there by whoever spawned it; this draws the
# light, the path behind it and the stars it bursts into on her, warm against all her silver.

const Night := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/night.gd")
const WARM := Color(1.0, 0.86, 0.50)
const CORE := Color(1.0, 0.98, 0.88)
const FLIGHT := 0.4
const TRAIL := 0.22

var age := 0.0
# Where it has been, in global coordinates, newest first, with the age it was there.
var path: Array[Array] = []
var light := Night.new()


func _ready():
	light.tint(CORE, WARM)
	add_child(light)


func _process(delta: float):
	age += delta
	path.push_front([global_position, age])
	while age - path.back()[1] > TRAIL:
		path.pop_back()
	paint()


func paint():
	light.wipe()
	var there := 1.0 - smoothstep(FLIGHT, FLIGHT + 0.10, age)
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	var triangles := PackedInt32Array()
	for i in path.size():
		var here := to_local(path[i][0])
		var next := to_local(path[mini(i + 1, path.size() - 1)][0])
		var before := to_local(path[maxi(i - 1, 0)][0])
		var k: float = (age - path[i][1]) / TRAIL
		var side := (next - before).orthogonal().normalized() * 6.5 * (1.0 - k)
		points.append_array([here + side, here - side])
		var color := Color(CORE.lerp(WARM, minf(k * 2.0, 1.0)), (1.0 - k) * 0.9)
		colors.append_array([color, color])
		if i > 0:
			var at := i * 2
			triangles.append_array([at - 2, at - 1, at, at - 1, at + 1, at])
	if triangles.size() > 0:
		light.solid(points, colors, triangles)
	# Sparks fall out of the path.
	for i in 7:
		var k := fposmod(age * 3.2 + i / 7.0, 1.0)
		var at := path[mini(int(k * path.size()), path.size() - 1)]
		light.star(to_local(at[0]) + Vector2(16.0 * (Night.chance(i, 1.0) - 0.5), 10.0 + 34.0 * k * Night.chance(i, 2.0)), 11.0 * sin(PI * k) * there, i)
	light.disc(Vector2.ZERO, 11.0 * there, Color(WARM, 0.35))
	light.disc(Vector2.ZERO, 6.0 * there, CORE)
	light.star(Vector2.ZERO, (34.0 + 5.0 * sin(age * 40.0)) * there, age * 2.0)
	light.scatter(Vector2.ZERO, age - FLIGHT, 16, 14.0, 130.0, 24.0, 0.5, 23)
	light.done()
