extends "res://SakuraMod/scenes/vfx/fourth_act/water/cel.gd"
# The Sword's own light, shared by her rig and the cuts she leaves: silver while she is cold, and
# gold, then red the more of her chains have burst. Flat shapes; no glow or smoke sprites.

const COLD := [Color(1.0, 1.0, 1.0), Color(0.80, 0.87, 1.0), Color(0.40, 0.48, 0.86), Color(0.13, 0.12, 0.34)]
const WARM := [Color(1.0, 1.0, 0.94), Color(1.0, 0.90, 0.50), Color(1.0, 0.62, 0.16), Color(0.36, 0.13, 0.10)]
const HOT := [Color(1.0, 0.98, 0.84), Color(1.0, 0.68, 0.18), Color(0.94, 0.24, 0.05), Color(0.33, 0.03, 0.07)]
# From here on she is no longer silver at all: one chain is enough. Halfway between is only mud.
const KINDLED := 0.25
# Her chains: lit, in shade, ink.
const IRON := [Color(0.93, 0.95, 1.0), Color(0.56, 0.60, 0.76), Color(0.11, 0.09, 0.20)]
const LINK := 12.0
const FINENESS := 4.0

static var pictures: Array[ImageTexture] = []
var links_: Array[Array] = []


func _init():
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS


# White, light, middle and dark, for a heat from 0 to 1.
static func tone(step: int, heat: float) -> Color:
	if heat < KINDLED:
		return COLD[step].lerp(WARM[step], heat / KINDLED)
	return WARM[step].lerp(HOT[step], (heat - KINDLED) / (1.0 - KINDLED))


static func paint(material: ShaderMaterial, heat: float):
	for i in 4:
		material.set_shader_parameter(["white", "light", "middle", "dark"][i], tone(i, heat))


static func chance(i: int, salt: float) -> float:
	return absf(fmod(sin(i * 12.9898 + salt * 78.233) * 43.7585, 1.0))


# A splinter: a needle that is widest near its head.
func splinter(at: Vector2, way: Vector2, long_: float, wide: float, heat: float):
	if long_ < 2.0 or wide < 0.3:
		return
	var side := way.orthogonal() * wide
	var waist := at - way * long_ * 0.3
	face([at, waist + side, at - way * long_, waist - side], [tone(0, heat), tone(1, heat), tone(2, heat), tone(0, heat)])


# A four-pointed gleam in her colours.
func glint(at: Vector2, size: float, angle: float, heat: float):
	if size < 1.5:
		return
	for i in 4:
		var out := Vector2.from_angle(angle + i * PI * 0.5) * size * (1.0 if i % 2 else 0.6)
		var waist := out.normalized().orthogonal() * maxf(size * 0.07, 0.8)
		face([at - waist, at + out, at + waist], [tone(0, heat), tone(1, heat), tone(0, heat)])


# One link: seen on edge (0) a bar, flat (1) a ring; 2 is the plate a chain is bolted to. Painted once, smoothly, and then only laid out: a
# polygon this small would show its steps.
func ring(at: Vector2, angle: float, look: int, size: float):
	if size < 0.05:
		return
	if pictures.is_empty():
		pictures = [picture(0), picture(1), picture(2)]
	# Lit from above, whichever way it runs.
	var upright := 1.0 if cos(angle) >= 0.0 else -1.0
	links_.append([pictures[look], Transform2D(angle, Vector2(1.0, upright) * size / FINENESS, 0.0, at)])


static func picture(look: int) -> ImageTexture:
	var seen_flat := look == 1
	var image := Image.create_empty(120, 80, false, Image.FORMAT_RGBA8)
	var high := 7.4 if seen_flat else 3.0
	for y in 80:
		for x in 120:
			var p := Vector2(x + 0.5 - 60.0, y + 0.5 - 40.0) / FINENESS
			var off := Vector2(maxf(absf(p.x) - (LINK - high), 0.0), p.y).length() - high
			if seen_flat:
				off = absf(off + 1.9) - 1.9
			elif look == 2:
				off = (Vector2(p.x / 13.0, p.y / 4.6).length() - 1.0) * 4.6
			var tone_: Color = IRON[0] if p.y < (-1.0 if seen_flat else 0.3) or (seen_flat and p.y > 2.0 and p.y < 4.6) else IRON[1]
			if look == 2:
				# Dull iron with a lit rim, and the dark eye the chain comes out of.
				var eye := Vector2(p.x / 5.0, p.y / 1.9).length()
				tone_ = IRON[2] if eye < 1.0 else (IRON[1].darkened(0.1) if off > -1.3 and p.y < 0.0 else IRON[1].darkened(0.5))
			var color: Color = IRON[2].lerp(tone_, clampf(0.5 - off * FINENESS * 0.5, 0.0, 1.0))
			color.a = clampf(0.5 - (off - 1.5) * FINENESS * 0.5, 0.0, 1.0)
			image.set_pixel(x, y, color)
	image.generate_mipmaps()
	return ImageTexture.create_from_image(image)


func wipe():
	super.wipe()
	links_.clear()


func _draw():
	for link in links_:
		draw_set_transform_matrix(link[1])
		draw_texture(link[0], Vector2(-60, -40))
	draw_set_transform_matrix(Transform2D.IDENTITY)
	super._draw()
