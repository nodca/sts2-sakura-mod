extends Node2D
# The flat drawing Freeze, Rain and Shadow share: cel facets, glints and thin ink. The blues are
# Freeze's and Rain's; Shadow brings its own colours (earth/shadow/umbra.gd).
# Painted afresh every frame: wipe(), any number of shapes, done(). It holds no clock.

const LIGHT := Color(0.74, 0.95, 1.0)
const MID := Color(0.30, 0.72, 0.98)
const DEEP := Color(0.12, 0.38, 0.86)
const INK := Color(0.06, 0.17, 0.46)
# How far the floor is tipped towards us.
const SLANT := 0.24
const LAMP := Vector2(-0.6, -0.8)

# Laid over everything drawn until changed.
var fade := 1.0
var flash := 0.0
var shapes: Array[Array] = []


func wipe():
	shapes.clear()
	fade = 1.0
	flash = 0.0


func done():
	queue_redraw()


func _draw():
	for shape in shapes:
		if shape[0] is MultiMesh:
			draw_multimesh(shape[0], null)
		elif shape[0] is PackedInt32Array:
			RenderingServer.canvas_item_add_triangle_array(get_canvas_item(), shape[0], shape[1], shape[2])
		elif shape[0] is Vector2:
			draw_circle(shape[0], shape[1], shape[2], true, -1.0, true)
		elif shape.size() == 2:
			draw_primitive(shape[0], shape[1], PackedVector2Array())
		else:
			draw_polyline(shape[0], shape[1], shape[2], true)


func face(points: PackedVector2Array, colors: PackedColorArray):
	for i in colors.size():
		colors[i] = colors[i].lerp(Color.WHITE, flash)
		colors[i].a *= fade
	shapes.append([points, colors])


# Any number of triangles in one call, for shapes too long or too round for face().
func solid(points: PackedVector2Array, colors: PackedColorArray, triangles: PackedInt32Array):
	for i in colors.size():
		colors[i] = colors[i].lerp(Color.WHITE, flash)
		colors[i].a *= fade
	shapes.append([triangles, points, colors])


func disc(at: Vector2, radius: float, color: Color):
	if radius > 0.5:
		shapes.append([at, radius, Color(color.lerp(Color.WHITE, flash), color.a * fade)])


func line(points: PackedVector2Array, color: Color, width: float, alpha := 1.0):
	if alpha * fade > 0.01:
		shapes.append([points, Color(color, alpha * fade), width])


func ink(outline: PackedVector2Array, width := 2.2):
	outline.append(outline[0])
	line(outline, INK.lerp(LIGHT, flash), width, 0.85)


static func up(lean: float) -> Vector2:
	return Vector2(sin(lean), -cos(lean))


# The side of an axis that faces the light.
static func lit(axis: Vector2) -> Vector2:
	var side := axis.orthogonal()
	return side if side.dot(LAMP) > 0.0 else -side


# A four-pointed gleam.
func gleam(at: Vector2, size: float, angle := 0.0):
	if size < 1.5:
		return
	for i in 4:
		var out := Vector2.from_angle(angle + i * PI * 0.5) * size * (1.0 if i % 2 else 0.62)
		var waist := out.normalized().orthogonal() * size * 0.075
		face([at - waist, at + out, at + waist], [Color.WHITE, Color(LIGHT, 0.8), Color.WHITE])


static func flat(p: Vector2) -> Vector2:
	return Vector2(p.x, p.y * SLANT)
