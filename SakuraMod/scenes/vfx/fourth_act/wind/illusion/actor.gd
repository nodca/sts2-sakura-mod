extends Node2D
# One of Illusion's bodies. The real one owns the clock and its projections follow it, so every
# body acts, throws its reflection and spins its gauze alike: nothing here may tell them apart.

const Stage := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/stage.gd")
const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const SILK := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/silk.gdshader")
const SLIP := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/slip.gdshader")
const SCALE := 600.0 / 864.0
const FEET := Vector2(0, 234)
const REFLECTION := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/reflection.gdshader")
# Seconds after a strike begins: a reflection leaves, and reaches the mirror as it opens.
const LEAVES := 0.05
const ARRIVES := 0.33
const ECHO := 0.26

var projection := false
var group: StringName
var body := Sprite2D.new()
var shared: Stage
var local: Stage
var standee: Sprite2D
var dying := false
var back := Brush.new()
var front := Brush.new()
var ghosts: Array[Sprite2D] = []
var haunted := 0
var echo := ECHO
var clock := 0.0


func _ready():
	standee = get_parent()
	# Everything below the actor is measured in combat pixels.
	scale = Vector2.ONE / standee.scale
	body.scale = Vector2.ONE * SCALE
	back.ink = SILK
	front.ink = SILK
	add_child(back)
	add_child(body)
	add_child(front)
	if not projection:
		shared = Stage.new()
		add_child(shared)
		shared.begin("Idle")
		add_to_group(group)
		bind_stage(shared)
	else:
		find_source()


# The left projection may enter the room before the real body. It stays empty until bound.
func find_source():
	var source = get_tree().get_first_node_in_group(group)
	if source != null:
		bind_stage(source.shared)


func bind_stage(stage: Stage):
	shared = stage
	body.texture = shared.get_texture()
	standee.self_modulate.a = 0.0
	# Use the same sweep and silhouette on every copy, not independent wind noise.
	standee.material = null


func begin(action: String, aims := PackedVector2Array(), fast := false) -> bool:
	if dying or not is_instance_valid(shared):
		return false
	if action in ["Hit", "ProjectionFade"]:
		if action == "Hit" and shared.stop >= 0:
			return false
		dying = action == "ProjectionFade"
		if not local:
			local = Stage.new()
			add_child(local)
		local.begin(action)
		body.texture = local.get_texture()
		if dying:
			body.material = ShaderMaterial.new()
			body.material.shader = SLIP
	elif not projection:
		end_hit()
		dying = action == "Death"
		shared.begin(action, aims, fast)
	return true


func contact(action: String):
	if is_instance_valid(shared) and shared.clip == action:
		shared.contact()


# The real body was found: every image doubles for a moment, then settles.
func reveal():
	echo = 0.0


func end_hit():
	if local:
		local.queue_free()
		local = null
		body.texture = shared.get_texture()
		body.self_modulate = Color.WHITE


func _process(delta):
	if not is_instance_valid(shared):
		if projection and not dying:
			find_source()
		return
	clock += delta
	echo = minf(echo + delta, ECHO)
	if projection and shared.clip == "Death" and not dying:
		begin("ProjectionFade")
	if local:
		if local.finished:
			if dying:
				hide()
				set_process(false)
			else:
				end_hit()
		elif dying:
			body.material.set_shader_parameter("slip", local.frame / 12.0)
		else:
			body.self_modulate = Color.WHITE * (1.0 + 0.55 * (1.0 - smoothstep(0, 4, local.frame)))
			body.self_modulate.a = 1
	elif dying:
		body.self_modulate.a = 1.0 - smoothstep(20, 34, shared.frame)
		if shared.finished:
			hide()
			set_process(false)
	paint()


func paint():
	back.wipe(clock)
	front.wipe(clock)
	haunted = 0
	if not dying:
		match shared.clip:
			"BeguilingStrike":
				for aim in shared.aims:
					cast_reflection(to_local(aim))
			"LuredFall":
				for aim in shared.aims:
					spin_lure(to_local(aim) + FEET)
			"Reweave":
				if shared.stop >= 0:
					unwind(shared.clock / 0.6)
		if echo < ECHO:
			var t := echo / ECHO
			for side in [-1.0, 1.0]:
				ghost(Vector2(side * 105.0 * (1.0 - pow(1.0 - t, 2.0)), 0), 1.0 - t, 0.8 * (1.0 - t))
	for i in range(haunted, ghosts.size()):
		ghosts[i].hide()
	back.done()
	front.done()


# A copy of the body as it is this very frame, turned about its upright axis.
func ghost(at: Vector2, facing: float, strength: float):
	if haunted == ghosts.size():
		var made := Sprite2D.new()
		made.material = ShaderMaterial.new()
		made.material.shader = REFLECTION
		add_child(made)
		move_child(made, back.get_index() + 1)
		ghosts.append(made)
	var copy := ghosts[haunted]
	haunted += 1
	copy.show()
	copy.texture = body.texture
	copy.position = at
	copy.scale = Vector2(SCALE * facing, SCALE)
	copy.material.set_shader_parameter("strength", strength)


# The body's reflection leaves it, turning, and is edge on where the mirror opens.
func cast_reflection(aim: Vector2):
	var t := (shared.clock - LEAVES) / (ARRIVES - LEAVES)
	if t <= 0.0:
		return
	var bow := aim * 0.5 + Vector2(0, -120)
	if t < 1.0:
		for i in 2:
			var s := clampf(t - i * 0.09, 0.0, 1.0)
			s = s * s * (3.0 - 2.0 * s)
			ghost(Brush.bend(Vector2.ZERO, bow, aim, s), absf(cos(s * PI * 1.5)), 0.85 - i * 0.55)
	var way := Brush.curve(Vector2.ZERO, bow, aim)
	for side in [-1.0, 1.0]:
		var hem := PackedVector2Array()
		for k in way.size():
			hem.append(way[k] + Vector2(0, side * (150.0 - 50.0 * sin(k / 24.0 * PI)) + 16.0 * sin(k * 0.6 + side)))
		back.stroke(hem, t * 1.1 - 0.62, t * 1.05 - 0.04, 9.0, 1.0, 0.7, 0.7, 0.0, side)


# Three ribbons run from the body down to the floor and along it to the target's feet.
func spin_lure(feet: Vector2):
	var t := (shared.clock - 0.04) / 0.46
	for i in 3:
		var from := Vector2((i - 1) * 55.0, 90.0 + 40.0 * (i % 2))
		var path := PackedVector2Array()
		var low := Vector2(lerpf(from.x, feet.x, 0.35), feet.y + 40.0 - i * 26.0)
		for k in 25:
			var s := k / 24.0
			path.append(Brush.bend(from, low, feet, s) + Vector2(0, 20.0 * sin(s * 9.0 + i * 2.1 - t * 3.0) * sin(s * PI)))
		front.stroke(path, t * 1.35 - 0.62 - i * 0.05, t * 1.2 - i * 0.05, 11.0 - i * 1.5, 1.0, 0.66, 0.7)


# Gauze unwinds from the spinning body in coils, then streams out sideways to become the veil.
func unwind(t: float):
	for i in 4:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 33:
			var s := k / 32.0
			var angle := i * TAU / 4.0 + s * 7.0 + t * 2.4
			var radius := lerpf(70.0, 175.0, smoothstep(0.0, 1.0, t)) * (0.55 + 0.45 * sin(s * PI))
			path.append(Vector2(cos(angle) * radius, lerpf(215.0, -215.0, s) + sin(angle) * radius * 0.24))
			depth.append(sin(angle))
		var late := i * 0.06
		for layer in [back, front]:
			layer.stroke(path, t * 1.3 - 0.75 - late, t * 1.5 - late, 13.0, 1.0, 0.55, 0.5, 0.0, 1.0, depth, 1.0 if layer == front else -1.0)
	var spread := (t - 0.42) / 0.62
	if spread <= 0.0:
		return
	for i in 10:
		var side := 1.0 if i % 2 else -1.0
		var y := -190.0 + 42.0 * i
		var path := PackedVector2Array()
		for k in 25:
			var s := k / 24.0
			path.append(Vector2(side * 520.0 * s, y * (1.0 - 0.3 * s) + 46.0 * sin(s * 5.0 + i * 1.7 - t * 4.0) * s))
		(front if i % 3 else back).stroke(path, 0.0, clampf(spread * 1.2 - 0.03 * (i % 4), 0.0, 1.0), 15.0, 1.0, 0.7, 0.35, 0.0, side)
