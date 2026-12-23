extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Envelope := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/envelope.gd")
const Brush := Envelope.Brush
const BREATH := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/breath.gdshader")
const RELEASE := 10
const HEIGHT := 11.5
const SCALE := 56.0
const RES := Vector2i(480, 920)
const FEET := Vector2(0, 234)
# The canopy bursts on this frame of Death; the basket reaches the ground on the other.
const POP := 10.5
const LANDS := 21.0
const CANOPY := Vector2(-5, -145)
const SILK: Dictionary[StringName, Color] = {&"ivory": Color(1.0, 0.96, 0.84), &"mint": Color(1.0, 0.83, 0.64),
	&"jade": Color(0.80, 0.66, 0.74), &"deep": Color(0.58, 0.13, 0.24)}

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/Float.glb").instantiate()
var silk := ShaderMaterial.new()
var clock := 0.0
var air := Brush.new()
var shreds := Brush.new()
var balloon := Envelope.new()


func _ready():
	contacts["Updraft"] = [RELEASE]
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/ink.gdshader")
	silk.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/float/silk.gdshader")
	silk.next_pass = ink
	model.get_node("Float/Skeleton3D/Gondola").material_override = silk
	mount(model, RES, HEIGHT, SCALE)
	air.tint = Envelope.AIR
	shreds.ink = BREATH
	shreds.tint = SILK
	for node in [balloon, air, shreds]:
		add_child(node)
	balloon.hide()


func pose(frame: float):
	super.pose(frame)
	var energy := 0.0
	if clip == "Updraft":
		energy = smoothstep(1, 8, frame) * (1.0 - smoothstep(RELEASE, 18, frame))
	elif clip == "Death":
		body.self_modulate.a = 1.0 - smoothstep(19, 25, frame)
	silk.set_shader_parameter("radiance", energy)
	for paint in [silk, silk.next_pass]:
		paint.set_shader_parameter("torn", clip == "Death" and frame >= POP)


func _process(delta: float):
	super(delta)
	clock += delta
	air.wipe(clock)
	shreds.wipe(clock)
	balloon.hide()
	if clip == "Updraft":
		breathe_in()
		beat()
	elif clip == "Death":
		burst()
	air.done()
	shreds.done()


# The wings close and draw the air in under the canopy, where it rounds into a balloon.
func breathe_in():
	if cursor >= RELEASE:
		return
	for i in 6:
		var t := (cursor - 0.7 * (i / 2)) / 7.5
		if t <= 0.0 or t >= 1.0:
			continue
		var side := 1.0 if i % 2 else -1.0
		var tier := i / 2
		var path := Brush.curve(Vector2(side * (225 - 30 * tier), 205 - 95 * tier), Vector2(side * (150 - 25 * tier), 5 - 10 * tier),
			Vector2(side * 16, 34 - 22 * tier))
		air.stroke(path, t * 1.15 - 0.45, t * 1.25, (13.0 - 2.5 * tier) * (1.0 - smoothstep(0.6, 1.0, t)), 1.0, 0.68, 0.7, 0.0, side)
	balloon.blow(Vector2.ZERO, Envelope.SMALL * smoothstep(2.0, 8.5, cursor), cursor * 0.10 - 0.9, 0.06 * sin(cursor * 1.3))


# The downbeat that lets it go.
func beat():
	var t := (cursor - RELEASE) / 11.0
	if t <= 0.0:
		return
	var run := 1.0 - pow(1.0 - clampf(t, 0.0, 1.0), 2.2)
	if t < 1.0:
		for i in 4:
			var side := 1.0 if i % 2 else -1.0
			var tier := i / 2
			var path := Brush.curve(Vector2(side * (62 + 18 * tier), 78), Vector2(side * (205 - 45 * tier), 84), Vector2(side * (168 - 38 * tier), 214))
			air.stroke(path, run * 0.95 - 0.4, run * 1.25, (17.0 - 5.0 * tier) * (1.0 - smoothstep(0.3, 0.9, t)), 1.0, 0.6, 0.6, 0.0, -side)
	air.sweep_ground(FEET, (t - 0.12) / 1.1, 250.0, 0.0, 1.0)


# Death: the canopy bursts, its gores flutter down after the basket, and the wings moult.
func burst():
	var t := (cursor - POP) / 9.0
	if t > 0.0 and t < 1.0:
		var run := 1.0 - pow(1.0 - t, 2.6)
		for i in 9:
			var way := Vector2.from_angle(i * TAU / 9.0 + 0.3)
			var side := 1.0 if way.x > 0.0 else -1.0
			var path := Brush.scroll(Brush.curve(CANOPY + way * 55, CANOPY + way * 120, CANOPY + way * (175 + 22 * (i % 3)) + Vector2(0, -10)), 22.0, side, 0.8)
			air.stroke(path, run * 0.85 - 0.3, run * 1.05, (16.0 - 5.0 * (i % 2)) * (1.0 - smoothstep(0.35, 1.0, t)), 1.0, 0.6, 0.5, 0.0, side)
	var fade := 1.0 - smoothstep(29.0, 35.5, cursor)
	for i in 10:
		var age := cursor - POP - 0.25 * (i % 3)
		if age <= 0.0:
			continue
		var way := Vector2.from_angle(i * TAU / 10.0 + 0.5 + 0.35 * sin(i * 4.1))
		var far := (1.0 - exp(-age * 0.34)) * (30.0 + 38.0 * ((i * 3) % 5))
		var sway := sin(age * 0.42 + i * 1.9)
		var at := CANOPY + way * (40.0 + far) + Vector2(16.0 * sway * minf(age / 6.0, 1.0), (0.26 + 0.11 * ((i * 7) % 4)) * age * age)
		# Each gore keeps its cut: long, pointed at both ends, and folds as it falls.
		var along := Vector2.from_angle(way.angle() + PI * 0.5 + 0.9 * sway + 0.05 * age * (1.0 if i % 2 else -1.0))
		var bow := along.orthogonal() * (20.0 + 16.0 * sin(age * 0.5 + i))
		var length := 64.0 - 9.0 * (i % 3)
		shreds.stroke(Brush.curve(at - along * length, at + bow, at + along * length), 0.0, 1.0,
			(25.0 - 4.0 * (i % 3)) * (0.55 + 0.45 * absf(cos(age * 0.33 + i))) * fade, 1.0, 0.5, 0.12, 0.0, 1.0 if i % 2 else -1.0)
	for i in 7:
		var fall := (cursor - 14.0 - 1.1 * i) / 15.0
		if fall <= 0.0 or fall >= 1.0:
			continue
		var side := 1.0 if i % 2 else -1.0
		var at := Vector2(-20 + side * (40 + 13 * i) + 22 * sin(fall * 5.0 + i), 120 + 5 * i - 85 * sin(fall * 2.1) + 90 * fall * fall)
		air.feather(at, side * (0.7 + 0.8 * sin(fall * 5.0 + i)), 0.55 + 0.08 * (i % 3), sin(PI * pow(fall, 0.7)) * fade)
	air.sweep_ground(FEET + Vector2(-30, 0), (cursor - LANDS) / 12.0, 130.0, 0.0, 1.0)
