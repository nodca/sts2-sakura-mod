extends "window.gd"
# TidalDraw on one player: a whirlpool climbs around them, clenches as the blow lands, and is
# drawn back to her as a stream, with whatever block it broke off riding along.

# Where the stream goes home, from the middle of her standee.
const HOME := Vector3(-40, 240, 60)
# It holds them this long after the blow before it is drawn off.
const HOLD := 0.25
# If she never calls it back, it falls in this long and its pool dries up in twice that.
const FALL := 0.75
# The stream's head is home, then its tail, this long after it sets out.
const RETURN := 0.42
const CLOSE := 0.95

var centre := Vector2.ZERO
var floor_y := 0.0
var track: Curve3D
var total := 0.0
var climb := 0.0
var wet := 0.0
var wound := 0.0
var share := 0.0
var busy := false
# She has called it back.
var called := false
# Seconds since the blow, and since she began to draw it back; -1 before.
var struck := -1.0
var drawn := -1.0


func _init():
	super()
	shape.set_shader_parameter("plain", true)


func rise(at: Vector2, ground: float, finer: bool):
	detail = 0.8 if finer else 0.55
	centre = at
	floor_y = ground
	climb = 0.0
	wet = 0.0
	wound = 0.0
	struck = -1.0
	drawn = -1.0
	called = false
	busy = true
	open(Rect2(centre, Vector2.ZERO).grow(300.0).expand(Vector2(260, 380)).expand(Vector2(centre.x, floor_y + 90.0)))
	pose()


# `t` runs from 0 as she reaches out to 1 at the blow.
func follow(t: float):
	wet = smoothstep(0.0, 0.3, t)
	climb = smoothstep(0.16, 0.95, t)


func strike():
	wet = 1.0
	climb = 1.0
	struck = 0.0


# `amount` is how much block it took, 0 to 1.
func draw(amount: float):
	share = amount
	called = true
	var from := Vector3(centre.x + 40.0, lerpf(centre.y, floor_y, 0.35), 60)
	var way := Vector2(from.x, from.y).lerp(Vector2(HOME.x, HOME.y), 0.5)
	track = path([Vector3(centre.x - 90.0, floor_y - 40.0, 0), from, Vector3(lerpf(from.x, HOME.x, 0.3), from.y - 95.0, 90),
		Vector3(way.x + 60.0, way.y - 105.0, 40), Vector3(HOME.x - 110.0, HOME.y - 90.0, 40), HOME] as Array[Vector3])
	total = track.get_baked_length()


func advance(delta: float):
	if not busy:
		return
	flow(delta)
	wound += delta * lerpf(5.0, 13.0, climb)
	if struck >= 0.0:
		struck += delta
	if drawn >= 0.0:
		drawn += delta
	elif called and struck >= HOLD:
		drawn = 0.0
	if drawn > CLOSE or drawn < 0.0 and struck > FALL * 2.0:
		leave()
		return
	pose()


func leave():
	busy = false
	close()


func pose():
	var tall := floor_y - centre.y
	# It clenches on the blow, then sinks, faster once it is being drawn off.
	var clench := 1.0 - 0.24 * smoothstep(0.0, 0.05, struck) * (1.0 - smoothstep(0.06, 0.3, struck))
	var sunk := smoothstep(HOLD, FALL, maxf(struck, 0.0))
	if drawn >= 0.0:
		sunk = maxf(sunk, smoothstep(0.0, 0.30, drawn))
	var up := climb * (1.0 - sunk)
	shape.set_shader_parameter("eye", Vector3(centre.x, -floor_y + 6.0, 0))
	shape.set_shader_parameter("whirl", Vector4(tall * 0.62 * clench * (1.0 + 0.35 * sunk), tall * 1.75, up, wound))
	pool(0, Vector3(centre.x, floor_y - 2.0, -40), tall * 0.92 * wet * (1.0 - smoothstep(0.25, 0.7, drawn)) * (1.0 - smoothstep(FALL * 1.5, FALL * 2.0, struck if drawn < 0.0 else 0.0)))
	var stream := 0.0
	var tail := 0.0
	if drawn >= 0.0:
		stream = total * pow(clampf(drawn / RETURN, 0.0, 1.0), 1.4)
		tail = total * pow(clampf((drawn - 0.16) / (CLOSE - 0.32), 0.0, 1.0), 1.3)
	var there := stream - tail > 40.0
	water.get_node("Dragon").visible = there
	shape.set_shader_parameter("broken", share if there else 0.0)
	if there:
		shape.set_shader_parameter("rooted", 0.75 * (1.0 - smoothstep(0.0, 260.0, tail)))
		lay(track, tail, stream, lerpf(17.0, 40.0, share))
	# Where it comes home.
	var home := clampf((drawn - RETURN) / (CLOSE - RETURN), 0.0, 1.0)
	pool(1, HOME - Vector3(0, 4, 90), lerpf(130.0, 210.0, share) * smoothstep(0.0, 0.25, home) * (1.0 - smoothstep(0.7, 1.0, home)))
	crown(0, HOME, Vector3(0.1, 1, 0.42), lerpf(75.0, 150.0, share), home)
