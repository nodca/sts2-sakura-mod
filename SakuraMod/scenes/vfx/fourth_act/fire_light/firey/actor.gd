extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const SCALE := 50.0
const BREATH_START := 16
const BREATH_END := 24
# Arson: the wing flings the feathers here, and they stick when the blow lands.
const FLUNG := 9.0
const STUCK := 23
# Fireball: thrown, and home.
const THROWN := 14.0
const HOME := 25
# Over her head, between the raised wings; the ball rests on this point.
const HOVER := Vector2(-22, -262)
# By how many Burns it takes in.
const SUNS := [40.0, 62.0, 92.0]
const Flame := preload("flame.gd")
# What rig checks ask of a blow that crosses the room: from this frame on, `reach` tells how far it got.
const HANDED_OVER := {"FlameBreath": BREATH_START}
# Where Blaze burns behind her: a foot, how far it leans, and how tall and broad it gets.
const PYRE := [[Vector2(-62, 120), -0.10, 330.0, 74.0], [Vector2(70, 115), 0.12, 345.0, 78.0], [Vector2(-40, 0), -0.13, 270.0, 66.0],
	[Vector2(48, -10), 0.15, 285.0, 70.0], [Vector2(6, -50), 0.02, 250.0, 72.0], [Vector2(-56, 205), -0.22, 190.0, 50.0],
	[Vector2(66, 205), 0.24, 200.0, 52.0]]
# Where a player's Burns smoulder about their feet, in the order they catch.
const SPOTS := [Vector2(-92, 2), Vector2(98, -4), Vector2(-40, 16), Vector2(62, 14), Vector2(-134, 8), Vector2(142, 6), Vector2(12, 20)]

var model: Node3D = preload("Firey.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Firey/Skeleton3D")
var wing := skeleton.find_bone("Sickle.R")
var feather := skeleton.find_bone("Primary.11.R")
var jewel := skeleton.find_bone("Sunstone")
var mouth := skeleton.find_bone("Chant")
var flame := Flame.new()
var solar := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var target := Vector2.ZERO
# Everyone this move goes for: the middle and the feet, seen from here.
var marks := PackedVector2Array()
var feet := PackedVector2Array()
var tier := 0
# How long the blow has been waited for, and how long she has burned at all.
var held := 0.0
var clock := 0.0
var fling := Vector2.ZERO
# Her breath: how far it has got, how often it has struck, and how long ago.
var reach := 0.0
var strikes := 0
var struck := 1.0
# Blaze: its stacks, how far her fire has grown to match, and the flare of a new one.
var stacks := 0
var stoked := 0.0
var surge := 0.0
var pyre := Flame.new()
# Every player's feet, how many Burns wait there (0 to 3), and how far those fires have grown to match.
var hearths := PackedVector2Array()
var burns := PackedInt32Array()
var embers := PackedFloat32Array()


func _ready():
	contacts["Arson"] = [STUCK]
	contacts["FlameBreath"] = [BREATH_START]
	contacts["BreathKindle"] = [7]
	contacts["Fireball"] = [HOME]
	ink.shader = preload("ink.gdshader")
	solar.shader = preload("solar.gdshader")
	solar.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/firey/firey.png"))
	solar.set_shader_parameter("pigments", preload("pigments.png"))
	solar.next_pass = ink
	for part in skeleton.get_children():
		if part is MeshInstance3D:
			part.material_override = solar
			part.extra_cull_margin = 8.0
	# Before the body, so behind it.
	pyre.show_behind_parent = true
	add_child(pyre)
	add_child(flame)
	# Fit the spread wings as well as the narrow resting pose in the same camera.
	mount(model, Vector2i(1456, 1008), 11.52, SCALE)


func face(points: PackedVector2Array, ground: PackedVector2Array):
	marks.clear()
	feet.clear()
	for i in points.size():
		marks.append(to_local(points[i]))
		feet.append(to_local(ground[i]))


# The size of the fireball, before it is gathered.
func vary(variant: int):
	tier = clampi(variant, 0, 2)


# How much Blaze she has. Each new stack flares, on her and in every Burn.
func stoke(amount: int):
	if amount > stacks:
		surge = 1.0
	stacks = amount


# The Burns every player holds, as a size from 0 to 3, at their feet.
func smoulder(ground: PackedVector2Array, sizes: PackedInt32Array):
	hearths.clear()
	for p in ground:
		hearths.append(to_local(p))
	burns = sizes
	embers.resize(sizes.size())


# The effect of one strike, before it is shown.
func style_impact(effect: Node2D):
	if clip == "FlameBreath" and "strike" in effect:
		effect.strike = next_hit


func begin(action: String, aim := Vector2.ZERO) -> bool:
	var previous := clip
	if not super.begin(action, aim):
		return false
	tier = 0
	held = 0.0
	if clip == "FlameBreath":
		target = to_local(aim)
		strikes = 0
		struck = 1.0
	elif clip != "BreathKindle" or previous != "FlameBreath":
		target = to_local(aim) if clip == "Fireball" and aim != Vector2.ZERO else Vector2.ZERO
	return true


func joint(bone: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(bone).origin
	return Vector2(p.x, -p.y) * SCALE


# The frame of what flies. Waiting for the blow it does not stop dead, but creeps on.
func on_the_way() -> float:
	return cursor + 0.7 * (1.0 - exp(-held * 7.0))


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The first strike lands on 16. Every additional strike releases the same
	# eight-frame loop, regardless of how many Burns the battle has accumulated.
	if clip == "FlameBreath":
		strikes = next_hit
		struck = 0.0
		await_hit(BREATH_END, BREATH_END - BREATH_START)
	return true


func finish():
	if clip == "FlameBreath" and next_hit > 0:
		limit = -1
	else:
		super.finish()


func _process(delta: float):
	# A landed strike leaves the breath on its last frame, the same pose as the first.
	if clip == "FlameBreath" and limit >= 0 and cursor >= BREATH_END:
		cursor = BREATH_START
		player.seek(cursor / FPS, true)
	held = held + delta if limit >= 0 and cursor >= limit else 0.0
	clock += delta
	struck += delta
	super._process(delta)
	smoulder_on(delta)
	draw_fire()


func pose(frame: float):
	super.pose(frame)
	if clip == "Arson" and frame <= FLUNG:
		fling = joint(wing).lerp(joint(feather), 0.55)
	var heat := 0.0
	var blink := 0.0
	match clip:
		"Idle":
			blink = smoothstep(51, 54, frame) * (1.0 - smoothstep(55, 58, frame))
		"Hit":
			blink = smoothstep(0, 3, frame) * (1.0 - smoothstep(5, 10, frame))
		"Arson":
			heat = smoothstep(1, 9, frame) * (1.0 - smoothstep(12, 24, frame))
		"Fireball":
			blink = smoothstep(2, 5, frame) * (1.0 - smoothstep(7, 10, frame))
			heat = smoothstep(1, 12, frame) * (1.0 - smoothstep(15, 31, frame))
		"FlameBreath":
			heat = smoothstep(1, 12, frame) * (1.0 - smoothstep(24, 36, frame))
		"BreathKindle":
			blink = smoothstep(0, 4, frame) * (1.0 - smoothstep(15, 20, frame))
			heat = 1.0 - smoothstep(13, 31, frame)
		"Death":
			blink = smoothstep(2, 6, frame)
			var fade := smoothstep(16, 43, frame)
			solar.set_shader_parameter("release", fade)
			ink.set_shader_parameter("release", fade)
	var tail := smoothstep(BREATH_END, BREATH_END + 8.0, jet_frame()) if limit < 0 else 0.0
	reach = clampf((jet_frame() - 8.25) / (BREATH_START - 1 - 8.25), 0.0, 1.0) * (1.0 - tail)
	solar.set_shader_parameter("heat", maxf(heat, 0.45 * stoked))
	solar.set_shader_parameter("blink", blink)
	solar.set_shader_parameter("phase", frame * TAU * 5.0 / 96.0)


func draw_fire():
	flame.wipe()
	pyre.wipe()
	if is_processing():
		draw_embers()
		draw_pyre()
		if clip == "Death":
			draw_ashes()
		elif clip in ["FlameBreath", "BreathKindle"]:
			draw_breath()
		elif next_hit == 0 and clip == "Arson":
			draw_feathers()
		elif next_hit == 0 and clip == "Fireball":
			draw_ball()
	flame.done()
	pyre.done()


# Fires grow and die down in their own time, not at once.
func smoulder_on(delta: float):
	surge = move_toward(surge, 0.0, delta * 1.3)
	stoked = move_toward(stoked, 1.0 - pow(0.70, stacks), delta * 0.8)
	for p in embers.size():
		var goal := burns[p] / 3.0
		var rate := 0.9
		if clip == "Death":
			goal = 0.0
		elif clip == "Fireball" and cursor > 2.0 and next_hit == 0 and feet.size() and feet[0].distance_to(hearths[p]) < 60.0:
			# The ball drinks them up.
			goal = 0.0
			rate = 5.0
		embers[p] = move_toward(embers[p], goal, delta * rate)


# What waits in a player's piles burns low at their feet. It stays beside the feet, clear of the body.
func draw_embers():
	for p in embers.size():
		for i in SPOTS.size():
			var lit := clampf(embers[p] * SPOTS.size() - i, 0.0, 1.0)
			if lit <= 0.0:
				continue
			var n := p * 7 + i
			var tall := lerpf(34.0, 78.0, embers[p]) * lerpf(0.75, 1.2, Flame.chance(n, 1.0)) * lit * (1.0 + 1.1 * surge)
			var at: Vector2 = hearths[p] + SPOTS[i]
			flame.blaze(at, Flame.up(0.12 * sin(clock * 2.3 + n)), tall, 0.42 * tall, n + 30, clock * 9.0 + n)
			var k := fmod(clock * lerpf(0.5, 0.8, Flame.chance(n, 2.0)) + Flame.chance(n, 3.0), 1.0)
			flame.fleck(at + Vector2(9.0 * sin(k * 6.0 + n), -tall * 0.7 - 80.0 * k), Flame.up(0.4 * sin(k * 6.0 + n)), 17.0 * (1.0 - k) * lit, clock * 7.0 + n)
	flame.burn()


# Blaze: the fire at her back, taller with every stack.
func draw_pyre():
	var high := stoked * (1.0 + 0.55 * surge * smoothstep(0.0, 0.25, 1.0 - surge))
	if clip == "Death":
		high *= 1.0 - smoothstep(12.0, 32.0, cursor)
	if high <= 0.02:
		return
	var sway := joint(mouth) * 0.10
	for i in PYRE.size():
		var root_: Array = PYRE[i]
		var way := Flame.up(root_[1] + 0.07 * sin(clock * 1.9 + i * 2.0))
		pyre.blaze(root_[0] + sway, way, root_[2] * lerpf(0.42, 1.28, high), root_[3] * lerpf(0.65, 1.2, high), i + 50, clock * 8.0 + i, 0.42)
	for i in roundi(16.0 * high):
		var k := fmod(clock * lerpf(0.45, 0.8, Flame.chance(i, 21.0)) + Flame.chance(i, 22.0), 1.0)
		var x := lerpf(-170.0, 180.0, Flame.chance(i, 23.0))
		pyre.fleck(Vector2(x + 16.0 * sin(k * 6.0 + i), lerpf(60.0, -150.0, Flame.chance(i, 24.0)) - 230.0 * k), Flame.up(0.4 * sin(k * 6.0 + i)), 30.0 * sin(PI * k), clock * 7.0 + i)
	pyre.burn()


# The frame of the stream: opening her wings for Blaze, she lets the last of it go.
func jet_frame() -> float:
	return cursor + BREATH_END if clip == "BreathKindle" else cursor


# One stream leaves her mouth and forks towards everyone it strikes, since they are all struck at once. It grows
# with every strike, and splits round whoever it hits.
func draw_breath():
	if target == Vector2.ZERO:
		return
	var from := joint(mouth) + Vector2(-8, 0)
	var frame := jet_frame()
	if clip == "FlameBreath" and strikes == 0:
		# Drawing breath.
		var full := smoothstep(1.0, 8.0, frame) * (1.0 - smoothstep(9.0, 13.0, frame))
		for i in 7:
			var k := (frame - 5.0 * Flame.chance(i, 1.0)) / 5.0
			if k > 0.0 and k < 1.0:
				var out := Vector2.LEFT.rotated(lerpf(-1.3, 1.3, Flame.chance(i, 2.0)))
				flame.fleck(from + out * 150.0 * (1.0 - k * k), out, 34.0 * minf(k * 5.0, 1.0) * (1.0 - 0.4 * k), clock * 9.0 + i)
		flame.sun(from + Vector2(-14, 0), 24.0 * full, clock * 5.0)
	if frame <= 8.3 or frame >= BREATH_END + 8.0:
		return
	var power := minf(1.0 + 0.22 * maxf(strikes - 1, 0), 2.2)
	var pulse := exp(-struck * 7.0)
	var tail := smoothstep(BREATH_END, BREATH_END + 8.0, frame) if limit < 0 else 0.0
	var head := clampf((frame - 8.25) / (BREATH_START - 1 - 8.25), 0.0, 1.0)
	var goals := marks if marks.size() else PackedVector2Array([target])
	var middle := Vector2.ZERO
	for goal in goals:
		middle += goal / goals.size()
	const MANY := 12
	var run := clock * 22.0
	for goal in goals:
		var over := from.lerp(middle, 0.55)
		var ahead := (goal - over).normalized()
		# It breaks on the side she is on, so whoever it strikes stays in sight.
		var front := goal - ahead * 46.0
		var far := from.distance_to(front)
		var out := (over - from).normalized()
		if tail <= 0.0:
			flame.tongue(from, out, far * minf(0.42, head), 17.0 * power, 0.10, clock * 15.0, false)
		for i in MANY:
			# Each lick keeps its own shape while it travels.
			var lick := i - floori(run)
			var u := (i + fposmod(run, 1.0)) / MANY
			if u > head or u < tail:
				continue
			var way := (over.lerp(front, u) - from.lerp(over, u)).normalized()
			var wide := lerpf(10.0, 38.0, pow(u, 0.7)) * power * (1.0 + 0.30 * pulse)
			var at := bow(from, over, front, u) + way.orthogonal() * sin(u * 7.0 - clock * 15.0) * 7.0 * u * power
			var room := minf(1.0, (head + 0.05 - u) / 0.40)
			flame.tongue(at, way, far * 0.42 * room, wide, 0.12 if lick % 2 else -0.12, clock * 15.0 + lick, false)
			# What leaves the stream trails along it, and curls upwards as fire does.
			if lick % 2 == 0 and u > 0.08:
				var above := lick % 4 != 0
				var lean := lerpf(0.12, 0.24, Flame.chance(lick, 1.0)) * (1.0 if above else -0.7)
				flame.tongue(at, way.rotated(lean), far * lerpf(0.20, 0.32, Flame.chance(lick, 2.0)) * room * (1.0 if above else 0.7), wide * 0.75, 0.45 if above else 0.25, clock * 15.0 + lick, false)
		if strikes > 0 and tail < 0.9:
			split(front, ahead, minf(0.72 + 0.07 * strikes, 1.15) * (1.0 + 0.35 * pulse) * (1.0 - tail), power)
	flame.burn()


# The stream breaks on them and flies off to all sides, longest where nothing is in its way.
func split(at: Vector2, ahead: Vector2, size: float, power: float):
	for i in 9:
		var turn: float = [-1.75, -1.3, -0.95, -0.5, 0.55, 0.9, 1.25, 1.6, 2.1][i]
		var beat := 0.72 + 0.28 * sin(clock * 23.0 + i * 2.1)
		var long_: float = [105.0, 165.0, 120.0, 190.0, 200.0, 125.0, 180.0, 120.0, 90.0][i]
		var way := ahead.rotated(turn + 0.08 * sin(clock * 9.0 + i))
		flame.tongue(at - way * 12.0 * size, way, long_ * size * beat, lerpf(26.0, 36.0, Flame.chance(i, 41.0)) * size, 0.55 * signf(turn), clock * 14.0 + i, false)
	flame.ember(at, 24.0 * power)


static func bow(from: Vector2, over: Vector2, to: Vector2, u: float) -> Vector2:
	return from.lerp(over, u).lerp(over.lerp(to, u), u)


# The wing tip catches fire; then three feathers for everyone, one after another.
func draw_feathers():
	var lit := smoothstep(3.5, 8.5, cursor) * (1.0 - smoothstep(FLUNG, FLUNG + 4.0, cursor))
	flame.blaze(joint(wing).lerp(joint(feather), 0.55) + Vector2(4, 16), Flame.up(0.35), 165.0 * lit, 46.0 * lit, 3, clock * 13.0)
	flame.burn()
	var now := on_the_way()
	for p in feet.size():
		for i in 3:
			var u := (now - FLUNG - 1.1 * i) / (STUCK - FLUNG - 2.2)
			if u <= 0.0:
				continue
			var to: Vector2 = feet[p] + Flame.PLANTS[i]
			var over := fling.lerp(to, 0.5) + Vector2(0, -350.0 - 60.0 * i)
			u = minf(u, 1.0)
			var at := bow(fling, over, to, u)
			var way := (over.lerp(to, u) - fling.lerp(over, u)).normalized()
			way = way.slerp(Vector2.from_angle(Flame.LEANS[i]), smoothstep(0.7, 1.0, u))
			var end := Flame.feather_end(at, way, Flame.LONG)
			for k in 3:
				flame.tongue(end + way * 12.0, (-way).rotated((k - 1) * 0.30), (170.0 if k == 1 else 105.0) * smoothstep(0.0, 0.15, u), 19.0, 0.5 * (1 if k else -1), clock * 16.0 + i + k)
			for k in 3:
				var back := maxf(u - 0.07 * (k + 1) - 0.05, 0.0)
				flame.fleck(bow(fling, over, to, back) + Vector2(0, 14.0 * sin(clock * 9.0 + k * 2.0 + i)), -way, (25.0 - 6.0 * k) * smoothstep(0.1, 0.3, u), clock * 9.0 + k)
			flame.burn()
			flame.feather(at, way, Flame.LONG)


# A sun gathers over her head out of the fire at their feet, and she throws it down on them.
func draw_ball():
	var goal := target if target != Vector2.ZERO else (marks[0] if marks.size() else Vector2(-600, 0))
	var full: float = SUNS[tier]
	var grown := smoothstep(2.0, 11.0, cursor)
	var radius := full * (grown + 0.12 * sin(PI * smoothstep(8.0, 13.5, cursor)))
	var rest := HOVER - Vector2(0, full * 0.9)
	var now := on_the_way()
	var u := clampf((now - THROWN) / (HOME - THROWN), 0.0, 1.0)
	if u <= 0.0:
		var many: int = [6, 12, 20][tier]
		for i in many:
			var k := (cursor - 7.0 * Flame.chance(i, 1.0)) / 5.5
			if k <= 0.0 or k >= 1.0:
				continue
			var from := Vector2.from_angle(TAU * Flame.chance(i, 2.0)) * 250.0 + rest
			# Every other one comes from those it will fall on.
			if feet.size() and i % 2 == 0:
				from = feet[i / 2 % feet.size()] + Vector2((Flame.chance(i, 3.0) - 0.5) * 220.0, -10.0)
			var over := from.lerp(rest, 0.4) + Vector2(0, -150.0 if i % 2 == 0 else 0.0)
			var ease_ := k * k * (1.6 - 0.6 * k)
			var way := (over.lerp(rest, ease_) - from.lerp(over, ease_)).normalized()
			flame.fleck(bow(from, over, rest, ease_), -way, lerpf(46.0, 24.0, k) * minf(k * 6.0, 1.0), clock * 9.0 + i)
		flame.burn()
	# Drawn back a little before the throw.
	var from := rest + Vector2(26, -12) * smoothstep(10.0, 14.0, cursor)
	var flight := pow(u, 1.3)
	var over := from.lerp(goal, 0.45) + Vector2(0, -120)
	var ahead := (over.lerp(goal, flight) - from.lerp(over, flight)).normalized()
	flame.sun(bow(from, over, goal, flight), radius, clock * 2.6, ahead, smoothstep(0.02, 0.35, u))


# She burns away from the hem up. Fire runs along the edge, sparks leave it, and a few feathers fall free.
func draw_ashes():
	var up_ := smoothstep(14.0, 40.0, cursor)
	var edge := lerpf(215.0, -215.0, up_)
	var lively := smoothstep(13.0, 18.0, cursor) * (1.0 - smoothstep(33.0, 40.0, cursor))
	for i in 7:
		var x := (i - 3.0) / 3.0
		var broad := lerpf(82.0, 118.0, sin(PI * up_))
		flame.blaze(Vector2(x * broad + 10.0, edge + 26.0 * sin(i * 2.4 + clock * 3.0)), Flame.up(x * 0.35), lerpf(95.0, 150.0, Flame.chance(i, 31.0)) * lively, 44.0 * lively, i + 70, clock * 11.0 + i)
	flame.burn()
	for i in 30:
		var birth := 15.0 + 24.0 * Flame.chance(i, 32.0)
		var k := (cursor - birth) / lerpf(9.0, 15.0, Flame.chance(i, 33.0))
		if k <= 0.0 or k >= 1.0:
			continue
		var x := lerpf(-115.0, 125.0, Flame.chance(i, 34.0)) + 34.0 * sin(k * 4.0 + i)
		var y := lerpf(215.0, -215.0, smoothstep(14.0, 40.0, birth)) - 250.0 * k
		flame.fleck(Vector2(x, y), Flame.up(0.5 * sin(k * 5.0 + i)), lerpf(26.0, 48.0, Flame.chance(i, 35.0)) * (1.0 - k), clock * 9.0 + i)
	flame.burn()
	for i in 4:
		var birth: float = [17.0, 22.0, 27.0, 31.0][i]
		var k := (cursor - birth) / (54.0 - birth)
		if k <= 0.0 or k >= 1.0:
			continue
		var swing := sin(k * 7.0 + i * 1.7)
		var at := Vector2([-120.0, 118.0, -70.0, 80.0][i] + 46.0 * swing, lerpf(215.0, -215.0, smoothstep(14.0, 40.0, birth)) + 190.0 * k)
		var way := Vector2.DOWN.rotated(1.05 * cos(k * 7.0 + i * 1.7) * (1 if i % 2 else -1))
		var burnt := smoothstep(0.15, 0.95, k)
		flame.blaze(Flame.feather_end(at, way, 96.0, burnt), Flame.up(0.0), 54.0 * (1.0 - 0.6 * k), 17.0, i + 80, clock * 12.0)
		flame.burn()
		flame.feather(at, way, 96.0, burnt)


func cast_contact() -> float:
	return windup_seconds() - 1.0 / FPS if clip in ["Arson", "Fireball", "FlameBreath"] else -1.0


func owns_travel() -> bool:
	return clip in ["Arson", "Fireball", "FlameBreath"]
