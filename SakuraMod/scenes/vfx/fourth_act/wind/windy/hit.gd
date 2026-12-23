extends "res://SakuraMod/scenes/vfx/fourth_act/wind/windy/gale.gd"
# What Windy's wind does to the one it reaches. One scene per kind.

@export_enum("cut", "spin", "drill_through", "whirlwind", "bind", "stream_home", "break_ring") var kind := "cut"
# Which way a cut runs, in radians.
@export var angle := 2.4
# Which ring of the wind wall gave way.
var ring := 0
var age := 0.0


func _ready():
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	wipe(age)
	call(kind)
	done()


# A ribbon lashed across the target, rolling up beyond it.
func cut():
	var along := Vector2.from_angle(angle)
	var side := 1.0 if along.y > 0.0 else -1.0
	var bow := along.orthogonal() * side
	for i in 2:
		var t := age - i * 0.03
		var reach := 205.0 - i * 50.0
		var shift := bow * -38.0 * i
		var path := Brush.scroll(Brush.curve(shift - along * reach, shift + bow * reach * 0.62, shift + along * reach), 56.0 - i * 18.0, -side)
		var head := 1.0 - pow(1.0 - clampf(t / 0.15, 0.0, 1.0), 2.0)
		var tail := pow(clampf((t - 0.06) / 0.34, 0.0, 1.0), 1.4)
		front.stroke(path, tail, head, 24.0 - i * 13.0, 1.0, 0.42, 0.45, 0.0, side)
	needles(Vector2.ZERO, age / 0.26, PackedFloat32Array([angle - 0.35, angle, angle + 0.4]), 250.0, 5.0)


# The last lash goes right round the target and off to both sides.
func spin():
	var t := age / 0.42
	for i in 3:
		coil(Vector2(0, 40.0 - i * 6.0), -60.0 + i * 45.0, 10.0 + i * 55.0, i * 2.1 + 0.4, 1.35,
			func(s): return lerpf(110.0, 215.0, s) * (0.8 + 0.4 * minf(t, 1.0)),
			pow(clampf(t * 1.1 - 0.3, 0.0, 1.0), 1.3), 1.0 - pow(1.0 - clampf(t * 1.8, 0.0, 1.0), 2.0), 24.0 - i * 4.0)
	scatter(Vector2.ZERO, (age - 0.05) / 0.62, PackedFloat32Array([PI - 0.25, PI + 0.6, -0.5]), 290.0, 15.0, 46.0)
	needles(Vector2.ZERO, age / 0.24, PackedFloat32Array([0.5, 1.7, 2.9, 4.2, 5.5]), 230.0)


# The drill goes on through and comes apart behind the target.
func drill_through():
	var t := age / 0.34
	var run := 1.0 - pow(1.0 - clampf(t, 0.0, 1.0), 2.2)
	if t < 1.0:
		drill(Vector2(190, 0), Vector2(-430, 10), run * 0.75, 0.32 + run * 0.75, age * 26.0, 74.0 + 20.0 * run,
			1.0 - smoothstep(0.35, 1.0, t))
	scatter(Vector2(-10, 0), age / 0.66, PackedFloat32Array([PI - 0.62, PI + 0.62, PI + 0.05]), 340.0, 22.0, 60.0)
	needles(Vector2.ZERO, age / 0.24, PackedFloat32Array([PI, PI + 0.5, PI - 0.55, 1.35, -1.3, 0.4, -0.35]), 330.0, 8.0)


func whirlwind():
	# Closes on the target, then tears open.
	var shut := smoothstep(0.0, 0.09, age) * (1.0 - smoothstep(0.09, 0.2, age))
	var open := pow(clampf((age - 0.12) / 0.78, 0.0, 1.0), 0.8)
	whirl(Vector2.ZERO, 1.2 + age * 1.9, 1.0 + 0.12 * smoothstep(0.0, 0.25, age) - 0.10 * shut, open)
	front.sweep_ground(Vector2.ZERO, age / 0.62, 420.0)
	scatter(Vector2(0, -210), (age - 0.08) / 0.8, PackedFloat32Array([PI + 0.35, -0.4, PI - 0.15, 0.2]), 400.0, 22.0, 66.0)
	needles(Vector2(0, -170), age / 0.26, PackedFloat32Array([0.3, 1.2, 2.2, 3.0, 3.9, 4.6, 5.6]), 340.0, 9.0)


# Three ribbons wind on, draw tight and lie there a moment.
func bind():
	var tight := 1.0 - pow(1.0 - clampf(age / 0.34, 0.0, 1.0), 3.0)
	var slip := clampf((age - 0.52) / 0.3, 0.0, 1.0)
	for i in 3:
		var late := i * 0.05
		coil(Vector2(0, 30), -95.0 + i * 72.0, -50.0 + i * 72.0, i * 2.2 + tight * 2.6, 1.25,
			func(_s): return lerpf(230.0, 92.0 + 10.0 * (i % 2), tight) + 60.0 * slip * slip,
			slip, clampf((age - late) / 0.24, 0.0, 1.0), 13.0, 1.0, 0.3)
	needles(Vector2(0, 10), (age - 0.26) / 0.2, PackedFloat32Array([0.2, 2.9, 3.5, -0.4]), 190.0, 4.0)


# Unbroken bonds stream home. The scene flies left from the player; the ribbons trail it.
func stream_home():
	var travel: float = get_meta("travel_time")
	var out := minf(age / travel, 1.0)
	var tail := clampf((age - travel) / (0.9 * travel), 0.0, 1.0)
	for i in 3:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 41:
			var s := k / 40.0
			var x := (1.0 - s) * 360.0 * out
			var turn := x / 62.0 + age * 13.0 + i * TAU / 3.0
			path.append(Vector2(x + sin(turn) * 10.0, cos(turn) * 34.0 * sin(s * PI * 0.94)))
			depth.append(sin(turn))
		wind(path, depth, tail, 1.0, 11.0, 1.0, 0.7)


# A ring of the wall takes the blow, snaps and whips away towards the attacker.
func break_ring():
	var at := Vector2(-150, RINGS[clampi(ring, 0, RINGS.size() - 1)])
	var t := age / 0.55
	for i in 2:
		var side := 1.0 if i else -1.0
		var path := Brush.scroll(Brush.curve(at + Vector2(150, side * 26), at + Vector2(-40, side * 30), at + Vector2(-90, side * 150)), 42.0, side)
		front.stroke(path, pow(clampf(t * 1.1 - 0.12, 0.0, 1.0), 1.5), 0.45 + 0.55 * (1.0 - pow(1.0 - clampf(t * 1.6, 0.0, 1.0), 2.0)),
			17.0 * (1.0 - 0.7 * smoothstep(0.35, 0.9, t)), 1.0, 0.42, 0.5, 0.0, side)
	needles(at, age / 0.28, PackedFloat32Array([PI, PI - 0.4, PI + 0.45, PI - 0.95, PI + 1.0]), 210.0, 6.5)


# Heights of the wall's rings about Windy's centre, first to last.
const RINGS := [30.0, -65.0, 125.0, -150.0, 205.0]
