extends "res://SakuraMod/scenes/vfx/fourth_act/common/cel_actor.gd"

const Eclipse := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/eclipse.gd")
const Umbra := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/umbra.gd")
const Night := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/night.gd")
const Chain := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/chain.gd")
const Totality := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/totality.gd")
const SCALE := 52.0
const DROP := Vector2(0, -25)
const STRUCK := 38
const STRIKE := 17
# These are drawn below; the strokes for them in Syzygy.glb stay unseen.
const HANDED_OVER := {"EternalNight": 0, "Envelop": 0, "Nightfall": 0}
# In frames: when what a clip sends out leaves her and when it has reached everyone.
const SENT := {"EternalNight": [32.5, 36.8], "Envelop": [5.0, 19.8], "Nightfall": [10.5, 15.8]}
# Eternal Night, in frames: when a moon gathers between her hands and is whole, when it calls the
# one in the sky and that one answers.
const LIFT := [11.0, 22.0]
const CALL := 19.0
const ANSWER := 22.5
# How long the night stays total after the blow.
const LINGER := 11.0
# The radius of the moon between her hands.
const RAISED := 64.0
# Nightfall, in frames: when the moon has gone through and turns, is back, stands before her as a
# shield, folds up and lies in her hand again.
const TURNED := 19.5
const BACK := 26.0
const FOLD := [37.0, 43.0]
# Its radius in flight and as a shield, and the middle of the shield's circle.
const BLADE := 88.0
const SHIELD := 215.0
const BEFORE := Vector2(20, -8)
# Envelop, in frames: when her end of the chain lets go of everyone and is back in her hand.
const RECALL := [27.0, 35.0]
# Where the sky's moon stands when there is no painting behind her.
const NO_SKY := Vector2(-370, -490)

var bodies := PackedVector2Array([Vector2(-900, 0)])
var clock := 0.0
# How far what she sends has come, and how far the sky has closed.
var reach := 0.0
var totality := 0.0
var painting: TextureRect
var moon := Eclipse.new()
var threads := Night.new()
var front := Chain.new()
var shadows: Array[Umbra] = []


func _ready():
	contacts["Envelop"] = [21]
	contacts["Nightfall"] = [17]
	contacts["VeilReform"] = [27]
	contacts["EternalNight"] = [STRUCK]
	surface.shader = preload("nocturne.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/dark/dark.png"))
	surface.set_shader_parameter("open_arms", preload("res://SakuraMod/images/monsters/fourth_act/dark/action_frames/dark_action.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	mount_cel(preload("Dark.glb").instantiate(), preload("Syzygy.glb").instantiate(),
			preload("curves.json"), preload("ink.gdshader"),
			preload("syzygy.gdshader"), "Dark/Skeleton3D/Nocturne", SCALE)
	body.position = DROP
	for behind in [threads, moon]:
		behind.show_behind_parent = true
		add_child(behind)
		move_child(behind, 0)
	front.z_index = 1
	add_child(front)


func _exit_tree():
	close_sky(0.0)


func _process(delta: float):
	super._process(delta)
	clock += delta
	var pace := delta * (2.0 if fast_cast and limit >= 0 else 1.0)
	var total := clip == "EternalNight" and cursor > CALL and cursor < STRUCK + LINGER
	totality = move_toward(totality, 1.0 if total else 0.0, pace / (0.42 if total else 0.95))
	close_sky(smoothstep(0.0, 1.0, totality))
	reach = clampf(inverse_lerp(SENT[clip][0], SENT[clip][1], cursor), 0.0, 1.0) if SENT.has(clip) and limit >= 0 else 0.0
	paint()


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	# The room may hang its painting after she has entered it.
	if not is_instance_valid(painting) and is_inside_tree():
		painting = get_tree().get_first_node_in_group("eternal_night") as TextureRect
	return true


func face(points: PackedVector2Array, _feet: PackedVector2Array):
	if points.is_empty():
		return
	bodies.clear()
	for each in points:
		bodies.append(to_local(each))


func close_sky(depth: float):
	if is_instance_valid(painting):
		painting.material.set_shader_parameter("totality", depth)


# The middle of the moon in the painting, in global coordinates.
func high_moon() -> Vector2:
	if not is_instance_valid(painting):
		return to_global(NO_SKY)
	var small: Vector2 = painting.material.get_shader_parameter("moon_center")
	var near: Vector2 = painting.material.get_shader_parameter("loom_center")
	return painting.get_global_transform() * (painting.size * small.lerp(near, smoothstep(0.0, 1.0, totality)))


func joint(bone: String) -> Vector2:
	var skeleton: Skeleton3D = view.get_child(0).get_node("Dark/Skeleton3D")
	var at := skeleton.global_transform * skeleton.get_bone_global_pose(skeleton.find_bone(bone)).origin
	return Vector2(at.x, -at.y) * SCALE + DROP


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The impact scene takes over from here within the same frame.
	reach = 0.0
	paint()
	return true


func style_impact(effect: Node2D):
	if effect is Totality:
		effect.source = high_moon()
		effect.clock = clock


func pose(frame: float):
	super.pose(frame)
	if layer and frame >= HANDED_OVER.get(clip, INF):
		layer.hide()


func paint():
	threads.wipe()
	front.wipe()
	moon.hide()
	for each in shadows:
		each.hide()
	if clip == "EternalNight":
		var raised := (joint("Palm.L") + joint("Palm.R")) * 0.5 + Vector2(0, -74)
		if cursor < SENT.EternalNight[0]:
			var up := smoothstep(LIFT[0], LIFT[1], cursor)
			moon.hold(raised, RAISED * up, up * (1.0 + 0.5 * smoothstep(CALL, ANSWER, cursor)), clock)
			threads.gather(raised, inverse_lerp(3.0, 30.0, cursor), 26, 330.0, 17.0, 5)
			call_sky(raised)
		elif limit >= 0:
			eclipse_everyone(raised)
	elif clip == "Nightfall":
		throw_moon()
	elif clip == "Envelop":
		chain_everyone()
	threads.done()
	front.done()


# The crescent from her hand grows into a blade, goes through everyone and comes back to shield her.
func throw_moon():
	var hand := joint("Moon")
	if cursor < SENT.Nightfall[0]:
		var grown := smoothstep(3.0, SENT.Nightfall[0], cursor)
		threads.gather(hand, inverse_lerp(1.0, 14.0, cursor), 16, 210.0, 15.0, 8)
		front.crescent(hand, BLADE * grown, PI + 1.1 * (1.0 - grown))
		return
	if cursor >= BACK:
		var up := 1.0 - pow(1.0 - clampf(inverse_lerp(BACK, BACK + 3.5, cursor), 0.0, 1.0), 3.0)
		var down := smoothstep(FOLD[0], FOLD[1], cursor)
		if down >= 1.0:
			return
		front.crescent(BEFORE.lerp(hand, down), lerpf(lerpf(BLADE, SHIELD, up), 14.0, down), PI,
				lerpf(1.25, 0.92, up), lerpf(0.34, 0.15, up))
		# A gleam runs down its edge as it closes before her.
		var run := inverse_lerp(BACK + 1.0, BACK + 8.0, cursor)
		if run > 0.0 and run < 1.0:
			front.star(BEFORE + Vector2.from_angle(PI + lerpf(0.8, -0.8, run)) * SHIELD, 62.0 * sin(PI * run), run * 2.0)
		return
	for each in bodies:
		# Thinner and thinner behind it, where it has just been.
		for echo in range(4, 0, -1):
			var then := cursor - echo * 0.45
			if then > SENT.Nightfall[0]:
				front.fade = 0.34 - 0.07 * echo
				var ghost := flight(hand, each, then)
				front.crescent(Vector2(ghost.x, ghost.y), BLADE, ghost.z, 1.25, 0.20)
		front.fade = 1.0
		var now := flight(hand, each, cursor)
		front.crescent(Vector2(now.x, now.y), BLADE, now.z)


# Where the blade is at a frame (x, y) and the way its back is turned (z).
func flight(hand: Vector2, body_: Vector2, frame: float) -> Vector3:
	var through := body_ + Vector2(-190, 95)
	if frame < STRIKE:
		var k := clampf(inverse_lerp(SENT.Nightfall[0], SENT.Nightfall[1], frame), 0.0, 1.0)
		var at := hand.lerp(body_ + Vector2(70, -90), pow(k, 1.2)) - Vector2(0, 80.0 * sin(PI * k))
		return Vector3(at.x, at.y, PI - TAU * k - 0.6 * k)
	if frame < TURNED:
		var k := inverse_lerp(STRIKE, TURNED, frame)
		var at := (body_ + Vector2(70, -90)).lerp(through, 1.0 - (1.0 - k) * (1.0 - k))
		return Vector3(at.x, at.y, PI - 0.6 - 0.9 * k)
	var k := smoothstep(TURNED, BACK, frame)
	var at := through.lerp(BEFORE - Vector2(SHIELD - BLADE, 0), k) + Vector2(0, 45.0 * sin(PI * k))
	return Vector3(at.x, at.y, PI - 1.5 - (TAU - 1.5) * k)


# The chain creeps out of the hand with the star and winds round everyone; the impact scene pulls it
# tight, and what hangs between them stays taut until she lets go.
func chain_everyone():
	var hand := joint("Star")
	for each in bodies:
		if limit >= 0:
			if reach <= 0.0:
				continue
			var path := Chain.coil(each, 1.0)
			var lead := Chain.route(hand, Vector2(path[0].x, path[0].y), 1.0, clock)
			lead.append_array(path)
			front.lay(lead, Chain.length(lead) * reach)
		elif cursor < RECALL[1]:
			var lead := Chain.route(hand, each + Vector2(Chain.GIRTH[0] * 0.78, Chain.TOP), 0.12 * exp(-0.4 * (cursor - 21.0)) + 0.5 * smoothstep(RECALL[0], RECALL[1], cursor), clock)
			front.lay(lead, Chain.length(lead) * (1.0 - smoothstep(RECALL[0], RECALL[1], cursor)))


# A thread of light runs from her moon up to the other, which comes near.
func call_sky(from: Vector2):
	var high := to_local(high_moon())
	var run := inverse_lerp(CALL, ANSWER, cursor)
	if run <= 0.0 or run >= 1.5:
		return
	var tip := from.lerp(high, clampf(run * 1.15, 0.0, 1.0))
	threads.thread(from.lerp(high, clampf(run * 1.5 - 0.7, 0.0, 1.0)), tip, 4.0)
	threads.star(tip, 44.0, clock * 3.0)


# What she held between her hands falls on everyone the move is for, growing as it comes.
func eclipse_everyone(from: Vector2):
	while shadows.size() < bodies.size():
		var fresh := Umbra.new()
		fresh.z_index = 1
		add_child(fresh)
		shadows.append(fresh)
	var go := reach * reach * (2.2 - 1.2 * reach)
	for i in bodies.size():
		var to := bodies[i] + Umbra.OVER
		shadows[i].fall(from.lerp(to, go) - Vector2(0, 70.0 * sin(PI * go)), lerpf(RAISED, Umbra.RADIUS, go),
				lerpf(1.3, Umbra.AJAR, go), clock)


func owns_impact() -> bool:
	return clip == "VeilReform"
