extends "res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd"
# Sleep's own brush: veils of powder, and the moon and stars that go with them.

const CREAM := Color(1.0, 0.97, 0.80)
const LILAC := Color(0.84, 0.78, 1.0)
const NIGHT := Color(0.33, 0.28, 0.70)

var shapes: Array[Array] = []


func _init():
	ink = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/veil.gdshader")
	samples = 40
	dust = Color(0.66, 0.60, 0.94)


func wipe(time: float):
	super(time)
	shapes.clear()


func _draw():
	super()
	for shape in shapes:
		draw_colored_polygon(shape[0], shape[1])
		if shape[2] > 0.0:
			draw_polyline(shape[0] + PackedVector2Array([shape[0][0]]), Color(NIGHT, shape[1].a), shape[2], true)


func star(at: Vector2, size: float, tint := CREAM, angle := 0.0):
	if size < 1.0:
		return
	var points := PackedVector2Array()
	for i in 8:
		var way := Vector2.from_angle(i * PI / 4.0 + angle)
		points.append(at + way * size * ((1.0 if i % 4 else 0.78) if i % 2 == 0 else 0.24))
	shapes.append([points, tint, 0.0])


# A crescent bulging to the left, like the one on her wand. `depth` (0 to 0.45) is how full it is.
func crescent(at: Vector2, size: float, angle := 0.0, depth := 0.42, tint := CREAM, outline := 2.5):
	if size < 3.0 or depth < 0.05:
		return
	var points := PackedVector2Array()
	var tip := Vector2.from_angle(deg_to_rad(50.0))
	for i in 29:
		points.append(at + (Vector2.from_angle(deg_to_rad(lerpf(50.0, 310.0, i / 28.0))) * size).rotated(angle))
	var hollow := tip.distance_to(Vector2(depth, 0))
	var from := (tip - Vector2(depth, 0)).angle()
	for i in range(1, 24):
		points.append(at + ((Vector2(depth, 0) + Vector2.from_angle(lerpf(TAU - from, from, i / 24.0)) * hollow) * size).rotated(angle))
	shapes.append([points, tint, outline])


# A star that swells, drifts down and goes out, `t` from 0 to 1.
func falling_star(from: Vector2, drift: Vector2, t: float, size: float, index: int):
	if t <= 0.0 or t >= 1.0:
		return
	var at := from + drift * t + Vector2(10.0 * sin(t * 6.0 + index), 0)
	star(at, size * sin(PI * pow(t, 0.6)) * (0.8 + 0.2 * sin(t * 23.0 + index)), LILAC if index % 3 == 1 else CREAM, 0.25 * sin(t * 4.0 + index))
