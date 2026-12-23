extends Node2D
# A picture that breaks: first the cracks run through it, then every piece of it goes its own way.

const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const CELL := 62.0
const FALL := 2500.0
const WHOLE := [Color.WHITE, Color.WHITE, Color.WHITE]
const INK := Color("1e1129")

var picture: Texture2D
# Corners in the picture (from its middle, in pixels), their places on the texture, and the middle of each.
var pieces: Array[Array] = []
var size := Vector2.ZERO
var struck := Vector2.ZERO
var cracked := 0.0
# Seconds since it burst; the pieces come to rest on `deck`.
var flown := -1.0
var deck := 0.0


# `at` is where it was struck, from the middle of the picture.
func cut(from: Texture2D, extent: Vector2, at: Vector2):
	size = extent
	picture = from
	struck = at
	pieces.clear()
	var image := from.get_image()
	var many := Vector2i((size / CELL).round())
	var corner := func(x: int, y: int) -> Vector2:
		var jitter := Vector2(Steel.chance(x * 31 + y, 1.0) - 0.5, Steel.chance(x * 17 + y * 5, 2.0) - 0.5) * 0.72
		return (Vector2(x, y) + jitter) / Vector2(many)
	for y in many.y:
		for x in many.x:
			var a: Vector2 = corner.call(x, y)
			var b: Vector2 = corner.call(x + 1, y)
			var c: Vector2 = corner.call(x + 1, y + 1)
			var d: Vector2 = corner.call(x, y + 1)
			for corners in ([[a, b, c], [a, c, d]] if Steel.chance(x + y * 13, 3.0) > 0.5 else [[a, b, d], [b, c, d]]):
				piece(corners, image)


func piece(corners: Array, image: Image):
	var middle: Vector2 = (corners[0] + corners[1] + corners[2]) / 3.0
	if image != null and not image.is_empty():
		var seen := false
		for spot in [middle, (corners[0] + middle) * 0.5, (corners[1] + middle) * 0.5, (corners[2] + middle) * 0.5]:
			var pixel := Vector2i(spot * Vector2(image.get_size())).clamp(Vector2i.ZERO, image.get_size() - Vector2i.ONE)
			seen = seen or image.get_pixelv(pixel).a > 0.5
		if not seen:
			return
	var points := PackedVector2Array()
	for spot in corners:
		points.append((spot - middle) * size)
	pieces.append([points, PackedVector2Array(corners), (middle - Vector2(0.5, 0.5)) * size])


func _draw():
	if picture == null:
		return
	if flown < 0.0:
		draw_cracks()
	else:
		for i in pieces.size():
			draw_piece(i)


# Where the pieces have parted, the dark inside of it shows.
func draw_cracks():
	if cracked <= 0.0:
		return
	draw_texture_rect(picture, Rect2(-size * 0.5, size), false, INK)
	for each in pieces:
		var parted := smoothstep(0.0, 0.3, cracked * 1.2 - each[2].distance_to(struck) / 640.0)
		draw_set_transform(each[2], 0.0, Vector2.ONE * (1.02 - 0.10 * parted))
		draw_primitive(each[0], WHOLE, each[1], picture)
	draw_set_transform_matrix(Transform2D.IDENTITY)


func draw_piece(i: int):
	var home: Vector2 = pieces[i][2]
	# Those nearest the blow go first; the rest of it slumps after them.
	var wait := home.distance_to(struck) / 640.0 * 0.09
	var time := maxf(flown - wait, 0.0)
	var out := (home - struck * 0.55).normalized()
	var speed := out * lerpf(120.0, 560.0, Steel.chance(i, 5.0)) + Vector2(0, -lerpf(20.0, 420.0, Steel.chance(i, 6.0)))
	var floor_ := deck + lerpf(-34.0, 46.0, Steel.chance(i, 7.0))
	var landing := (-speed.y + sqrt(maxf(speed.y * speed.y + 2.0 * FALL * maxf(floor_ - home.y, 0.0), 0.0))) / FALL
	var aloft := minf(time, landing)
	var at := home + speed * aloft + Vector2(0, 0.5 * FALL * aloft * aloft)
	var lying := maxf(time - landing, 0.0)
	at.x += speed.x * 0.16 * (1.0 - exp(-lying * 9.0))
	var spin := lerpf(-9.0, 9.0, Steel.chance(i, 8.0))
	var tumble := cos(aloft * lerpf(5.0, 16.0, Steel.chance(i, 9.0)))
	var left := 1.0 - smoothstep(0.42 + 0.2 * Steel.chance(i, 10.0), 0.72 + 0.22 * Steel.chance(i, 10.0), flown)
	if left <= 0.0:
		return
	var form := Transform2D(aloft * spin, Vector2(left, left * (signf(tumble) if tumble != 0.0 else 1.0) * maxf(absf(tumble), 0.12)), 0.0, Vector2.ZERO)
	if lying > 0.0:
		form = Transform2D(0.0, Vector2(1.0, 0.34), 0.0, Vector2.ZERO) * form
	form.origin = at
	draw_set_transform_matrix(form)
	# Turning, a face goes dark or catches the light.
	var shade := Color.WHITE.darkened(0.5 * (1.0 - absf(tumble)))
	draw_primitive(pieces[i][0], [shade, shade, shade], pieces[i][1], picture)
	if tumble > 0.98 and time > 0.02 and lying <= 0.0:
		var gleam := Color(1.0, 0.95, 0.68, 0.85)
		draw_primitive(pieces[i][0], [gleam, gleam, gleam], pieces[i][1], null)
	draw_set_transform_matrix(Transform2D.IDENTITY)
