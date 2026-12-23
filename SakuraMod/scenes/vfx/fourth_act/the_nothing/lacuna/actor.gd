extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Void := preload("void.gd")
const Shatter := preload("shatter.gd")
const SCORE := preload("score.json")
const PIGMENTS := preload("pigments.png")
const BATTER := ["Batter", "BatterFour"]
const SCALE := 400.0 / 12.0
# ClassicTheNothingMonster.SphereRadius.
const WALL := 196.0
# Thump: the frame on which the ball leaves the wall. Batter: a shot's flight in frames.
const LAUNCH := 11
const FLIGHT := 4.0
# Destruction: her hands stay open about this frame until the last card is in, then close.
const TAKE := 20.5
const TAKE_LIMIT := 4.5
# 无: the wall leaves her, has passed everyone, and has closed on the target; her arms stay
# spread about the last until the move has resolved.
const SPREAD := 10
const PASSED := 18.5
const SEALED := 25
# 削弱: her hand starts down the wall, the strip comes free, and is round the target. Angles
# on the wall between which it is torn off.
const RIP := 10.0
const FREE := 14.5
const BOUND := 20
const RIP_FROM := 4.36
const RIP_TO := 2.62
# 强化: the wall is wrapped anew in three layers. Each lies on the sphere as a tilted circle:
# the lean of its long axis, how far its near side bows from it (clear of her face), and the
# frame it closes on.
const LAYERS: Array[Vector3] = [Vector3(0.36, 0.42, 11.0), Vector3(-0.52, 0.72, 14.5), Vector3(1.9, 0.88, 18.0)]
const LAYING := 6.5
# The dark she stands against, seen through the ball.
const DARK := Color(0.045, 0.06, 0.09, 0.50)

var model: Node3D = preload("ClassicTheNothing.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("TheNothing/Skeleton3D")
var palm := skeleton.find_bone("Palm.R")
var left_palm := skeleton.find_bone("Palm.L")
# The hand that throws each shot in turn.
var fingers: Array[int] = [skeleton.find_bone("Middle.R.3"), skeleton.find_bone("Middle.L.3")]
var surface := ShaderMaterial.new()
var gloom := Sprite2D.new()
var magic := Void.new()
var target := Vector2(-900, 0)
var clock := 0.0
# Where each throw left from, kept once it is on its way.
var origins: Dictionary[int, Vector2] = {}
# Destruction: cards are on their way in; for how long; seconds since the blow; where each
# card came through the wall and how long ago.
var taking := false
var sealing := false
var waited := 0.0
# Seconds since a gesture that was held got let go.
var let_go := 0.0
var since_blow := 0.0
var entries: Array[Vector3] = []
# Her sphere's material (the ambient layer over her), once it is there.
var shell: ShaderMaterial
var shell_root: CanvasItem


func _ready():
	contacts["StartVoid"] = [SEALED]
	# What she throws leaves on the swing and lands a few frames later.
	contacts["Thump"] = [17]
	contacts["Destruction"] = [12]
	contacts["Batter"] = [12, 18, 24]
	contacts["BatterFour"] = [12, 18, 24, 30]
	contacts["Strengthen"] = [int(LAYERS[-1].z)]
	contacts["Weaken"] = [BOUND]

	var ink := ShaderMaterial.new()
	ink.shader = preload("ink.gdshader")
	ink.set_shader_parameter("pigments", PIGMENTS)
	surface.shader = preload("lacuna.gdshader")
	surface.set_shader_parameter("pigments", PIGMENTS)
	surface.set_shader_parameter("portrait", preload("reference.png"))
	surface.set_shader_parameter("masks", preload("stencil.png"))
	surface.set_shader_parameter("vellum", preload("vellum.png"))
	surface.next_pass = ink
	skeleton.get_node("Lacuna").material_override = surface

	hang_gloom()
	# Same centre as the fixed 196 px sphere, three samples per axis at combat scale.
	mount(model, Vector2i(960, 1200), 12.0, SCALE)
	# Over her sphere, which is drawn over her.
	magic.z_index = 1
	add_child(magic)


func hang_gloom():
	var fill := GradientTexture2D.new()
	fill.width = 256
	fill.height = 256
	fill.fill = GradientTexture2D.FILL_RADIAL
	fill.fill_from = Vector2(0.5, 0.5)
	fill.fill_to = Vector2(1.0, 0.5)
	fill.gradient = Gradient.new()
	fill.gradient.offsets = PackedFloat32Array([0.0, 0.55, 0.985, 1.0])
	fill.gradient.colors = PackedColorArray([DARK, DARK, Color(DARK, DARK.a * 0.45), Color(DARK, 0.0)])
	gloom.texture = fill
	gloom.scale = Vector2.ONE * WALL * 2.0 / 256.0
	gloom.show_behind_parent = true
	gloom.modulate.a = 0.0
	add_child(gloom)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	origins.clear()
	sealing = false
	if action == "Destruction":
		taking = false
		since_blow = 0.0
		entries.clear()
	if aim != Vector2.ZERO:
		target = to_local(aim)
	return true


func contact(index: int) -> bool:
	if not super(index):
		return false
	if clip in ["StartVoid", "Weaken", "Strengthen"]:
		sealing = true
		let_go = 0.0
		waited = 0.0
	return true


# The move has resolved: the impact scene takes over from the circle or the strip she holds.
func finish():
	sealing = false
	super()


# Attacks wait for the rig's own wind-up, less the native pre-hit wait.
func cast_contact() -> float:
	return limit / FPS - 0.05 if clip in ["Thump", "Destruction"] or clip in BATTER else -1.0


# The hole opens where the shot was sent, as large as the shot deserves.
func style_impact(effect: Node2D):
	if not effect is Void:
		return
	if clip == "Destruction":
		# It has been open a crack since her hands came up, and gapes while they pull.
		effect.ball_radius = Void.SEED
		effect.hold = 0.34
	if clip not in BATTER:
		return
	var last: bool = next_hit == contacts[clip].size() - 1
	effect.at = wound(next_hit)
	effect.ball_radius = Void.LAST_BALL if last else Void.LIGHT_BALL
	effect.hole = Void.LAST_HOLE if last else Void.LIGHT_HOLE
	if last:
		effect.hold = 0.16


func wound(shot: int) -> Vector2:
	return Void.CHEST if shot == contacts[clip].size() - 1 else Void.WOUNDS[shot % Void.WOUNDS.size()]


# TheNothingCardTheftVfx: cards are coming, or the last one is in.
func take_cards(coming: bool):
	if clip == "Death" or coming == taking:
		return
	taking = coming
	waited = 0.0
	if coming and clip != "Destruction":
		# A hit in return broke the gesture off: raise the hands again.
		clip = "Destruction"
		cursor = TAKE
		next_hit = 1
		limit = -1
		player.play(clip, 0.15)
		player.seek(TAKE / FPS)
		pose(TAKE)


# One card is through the wall at `at` (global).
func take_card(at: Vector2):
	var here := to_local(at)
	entries.append(Vector3(here.x, here.y, 0.0))


# Where the cards are drawn to (global).
func card_focus() -> Vector2:
	return to_global(held())


# The hole she holds open before both palms.
func held() -> Vector2:
	return (at_bone(palm) + at_bone(left_palm)) * 0.5 + Vector2(-44, -2)


func advance(step: float):
	var about := -1.0
	if taking and clip == "Destruction":
		about = TAKE
	elif sealing and clip == "StartVoid":
		about = SEALED + 1.6
	elif sealing and clip == "Weaken":
		about = BOUND + 1.6
	elif sealing and clip == "Strengthen":
		about = LAYERS[-1].z + 2.0
	if about < 0.0 or limit >= 0:
		super(step)
		return
	waited += step
	if waited > TAKE_LIMIT:
		taking = false
		sealing = false
	# She keeps at it: a slow sway about the pose, reached at the clip's own pace.
	pose(move_toward(cursor, about + 1.6 * sin(waited * 4.2), step * FPS))


func pose(frame: float):
	super.pose(frame)
	var keys: Array = SCORE.data.clips[clip].keys
	var i := mini(floori(frame), keys.size() - 1)
	var j := mini(i + 1, keys.size() - 1)
	surface.set_shader_parameter("blink", lerpf(keys[i][0], keys[j][0], frame - i))
	surface.set_shader_parameter("lustre", lerpf(keys[i][1], keys[j][1], frame - i))
	if clip == "Death" and body.material is ShaderMaterial:
		body.material.set_shader_parameter("unseal", frame / SCORE.data.clips.Death.marks.Unsealed)
		body.material.set_shader_parameter("release", lerpf(keys[i][2], keys[j][2], frame - i))


func at_bone(bone: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(bone).origin
	return Vector2(p.x, -p.y) * SCALE


func _process(delta: float):
	super(delta)
	clock += delta
	find_shell()
	# The dark behind her goes when the wall breaks (shatter.gd).
	var unsealed := smoothstep(Shatter.BREAK - 1.0, Shatter.BREAK + 1.5, cursor) if clip == "Death" else 0.0
	gloom.modulate.a = shell_root.modulate.a * (1.0 - unsealed) if is_instance_valid(shell_root) else 0.0
	magic.wipe(clock)
	var gap := Vector4(-1, 0, 0.3, 0)
	var shove := Vector4(-1, 0, 0, 0.3)
	if clip == "Thump":
		shove = push_out()
	elif clip in BATTER:
		shove = flick()
	elif clip == "Destruction":
		shove = tear_open(delta)
	elif clip == "StartVoid":
		shove = drain_room()
	elif clip == "Weaken":
		shove = tear_strip()
		gap = torn_gap()
	elif clip == "Strengthen":
		shove = wrap_up(delta)
	elif clip == "Death":
		shove = shudder()
	magic.done()
	# Pushed the same way all round, the wall takes the dark behind her with it.
	gloom.scale = Vector2.ONE * (WALL + (shove.z if shove.w > PI else 0.0)) * 2.0 / 256.0
	if shell != null:
		shell.set_shader_parameter("shove", shove)
		shell.set_shader_parameter("gap", gap)


func find_shell():
	if is_instance_valid(shell_root):
		return
	shell = null
	var sphere := get_tree().get_first_node_in_group("nothing_sphere") as CanvasItem
	if sphere != null:
		shell = sphere.material
		shell_root = sphere.get_parent()


# Where the line from `from` towards `to` goes through the wall.
func through_wall(from: Vector2, to: Vector2) -> Vector2:
	var way := (to - from).normalized()
	var along := from.dot(way)
	return from + way * (-along + sqrt(maxf(along * along - from.length_squared() + WALL * WALL, 0.0)))


# Thump: she draws the wall in towards her palm, drives it out into a bulge, and the bulge
# comes away as a ball.
func push_out() -> Vector4:
	var hand := at_bone(palm)
	var goal := target + Void.CHEST
	var gate: Vector2 = origins.get(0, through_wall(hand, goal))
	var way := (goal - gate).normalized()
	var t := cursor - LAUNCH
	magic.draw_in(hand, cursor / 7.5, 12.0, 92.0, 7, 5.0, 1.5)
	for i in 3:
		var u := (cursor - 7.0 - i * 1.3) / 4.5
		if u > 0.0 and u < 1.0:
			magic.press(hand.lerp(gate, 0.18 + 0.78 * u), way, 26.0 + 34.0 * u, 12.0, 7.0, sin(u * PI))
	var amount: float
	if t < 0.0:
		amount = -24.0 * smoothstep(1.0, 6.5, cursor) * (1.0 - smoothstep(6.5, 8.0, cursor)) \
			+ 84.0 * pow(clampf((cursor - 7.0) / (LAUNCH - 7.0), 0.0, 1.0), 1.6)
	else:
		origins[0] = gate
		amount = 62.0 * exp(-t * 0.34) * cos(t * 0.95)
		if next_hit == 0:
			var run := pow(clampf(t / (contacts["Thump"][0] - LAUNCH), 0.0, 1.0), 0.85)
			var from := gate + way * 34.0
			var at := from.lerp(goal, run)
			var wake := PackedVector2Array([from, from.lerp(at, 0.5), at])
			for side in [-1.0, 1.0]:
				var off: Vector2 = way.orthogonal() * side
				magic.brush.stroke(Void.Brush.curve(wake[0] + off * 8.0, wake[1] + off * 40.0, wake[2] + off * 34.0),
					run * 0.55, 1.0, 9.0, 1.0, 0.7, 0.8, 0.0, side)
			magic.ball(at, lerpf(48.0, Void.HEAVY_BALL, run), way, 0.35 + 0.65 * smoothstep(0.0, 0.4, run), 0.0, 0.55 - 0.2 * run)
	var facing := gate.normalized()
	return Vector4(facing.x, facing.y, amount, 0.27 if amount > 0.0 else 0.4)


# Batter: each beat a fingertip flicks a small ball through the wall; the last is larger.
func flick() -> Vector4:
	var hits: Array = contacts[clip]
	var shove := Vector4(-1, 0, 0, 0.16)
	for n in hits.size():
		var last := n == hits.size() - 1
		var radius := Void.LAST_BALL if last else Void.LIGHT_BALL
		var tip := at_bone(fingers[n % fingers.size()])
		var t: float = cursor - (hits[n] - FLIGHT)
		if t < 0.0:
			# It gathers on the fingertip.
			var grown := clampf(1.0 + t / 3.5, 0.0, 1.0)
			if grown > 0.0:
				magic.draw_in(tip, grown, 4.0, 62.0 if last else 44.0, 5, 3.5, 1.6)
				magic.ball(tip, radius * 0.62 * grown, Vector2.LEFT, 0.0, 0.0, 0.4)
			continue
		if not origins.has(n):
			origins[n] = tip
		var from := origins[n]
		var to := target + wound(n)
		var gate := through_wall(from, to)
		# The wall gives where the shot went through, and springs back.
		var since := t - 0.6
		if since > 0.0 and since < 12.0:
			var facing := gate.normalized()
			shove = Vector4(facing.x, facing.y, (34.0 if last else 22.0) * exp(-since * 0.42) * cos(since * 1.1), 0.16 if last else 0.12)
		if next_hit > n:
			continue
		var run := pow(clampf(t / FLIGHT, 0.0, 1.0), 0.85)
		var bow := Vector2(0, (-1.0 if n % 2 == 0 else 1.0) * (54.0 if last else 84.0))
		var way := Void.Brush.curve(from, from.lerp(to, 0.5) + bow, to)
		var at := Void.Brush.bend(from, from.lerp(to, 0.5) + bow, to, run)
		var next := Void.Brush.bend(from, from.lerp(to, 0.5) + bow, to, run + 0.04)
		magic.brush.stroke(way, run * 0.6, run, 11.0 if last else 7.0, 1.0, 0.8, 0.8)
		magic.ball(at, lerpf(radius * 0.62, radius, minf(run * 2.0, 1.0)), (next - at).normalized(), 0.9 * smoothstep(0.0, 0.3, run), 0.0, 0.5)
	return shove


# Destruction: a drop of dark in each hand, run together into one hole she holds before her
# palms. The same hole opens on the target, and what it takes is drawn back into hers until
# her hands close on it.
func tear_open(delta: float) -> Vector4:
	var hands := [at_bone(palm), at_bone(left_palm)]
	var hole := held()
	var goal := target + Void.CHEST
	var way := (goal - hole).normalized()
	var joined := smoothstep(8.0, 10.5, cursor)
	var shut := smoothstep(24.0, 28.0, cursor)
	if cursor > 1.0 and joined < 1.0:
		for hand: Vector2 in hands:
			var at: Vector2 = hand.lerp(hole, joined)
			magic.draw_in(at, cursor / 8.0, 8.0, 66.0, 6, 4.0, 1.5)
			magic.ball(at, 17.0 * smoothstep(1.0, 6.0, cursor), Vector2.LEFT, 0.0, 0.0, 0.4)
	if next_hit == 0:
		# The crack on the target, widening with the hole in her hands.
		var crack := smoothstep(7.0, 11.0, cursor)
		if crack > 0.0:
			magic.draw_in(goal, crack, 10.0, 120.0, 8, 5.0, 0.9)
			magic.ball(goal, Void.SEED * crack, Vector2.LEFT, 0.0, 0.0, 0.7)
	else:
		since_blow += delta
	var gulp := 0.0
	for i in entries.size():
		entries[i].z += delta
		var age := entries[i].z
		gulp += exp(-age * 6.0) * smoothstep(0.0, 0.08, age)
		var u := age / 0.38
		if u < 1.0:
			# What is left of the card runs from the wall into the hole.
			var from := Vector2(entries[i].x, entries[i].y)
			for side in [-1.0, 0.0, 1.0]:
				var off: Vector2 = (hole - from).orthogonal().normalized() * side
				magic.brush.stroke(Void.Brush.curve(from + off * 34.0, from.lerp(hole, 0.5) + off * 26.0, hole),
					pow(u, 1.5), minf(u * 2.2, 1.0), 9.0 - 3.0 * absf(side), 1.0, 0.6, 0.6, 0.0, 1.0 if side >= 0.0 else -1.0)
	if joined > 0.0 and shut < 1.0:
		if next_hit > 0:
			magic.draw_in(hole, fposmod(since_blow * 1.5, 1.0), 26.0, 104.0, 9, 4.5, 1.3)
		magic.ball(hole, 35.0 * joined * (1.0 + 0.32 * minf(gulp, 1.0)), way, 0.0, shut, maxf(0.35, minf(gulp, 1.0)))
	# What the blow took streams back from the target.
	for i in 5:
		var u := (since_blow - 0.06 - i * 0.05) / 0.42
		if u <= 0.0 or u >= 1.0:
			continue
		var lift := Vector2(0, (i - 2) * 46.0)
		var path := Void.Brush.curve(goal + lift * 1.5, goal.lerp(hole, 0.5) + lift * 1.7 - Vector2(0, 40), hole)
		magic.brush.stroke(path, pow(u, 1.6), 1.0 - pow(1.0 - u, 2.0), 10.0 - 1.5 * absf(i - 2.0), 1.0, 0.6, 0.7, 0.0, 1.0 if i > 2 else -1.0)
	# Her fists shut: a last glint, and the wall springs back from being drawn in.
	var facing := hole.normalized()
	var drawn := -26.0 * smoothstep(13.0, 18.0, cursor) * (1.0 - smoothstep(24.0, 27.0, cursor))
	var after := cursor - 26.5
	if after > 0.0:
		for i in 6:
			var ray := Vector2.from_angle(i * TAU / 6.0 + 0.35)
			var t := after / 4.5
			if t < 1.0:
				magic.brush.stroke(PackedVector2Array([hole + ray * 8.0, hole + ray * (30.0 if i % 2 else 52.0)]), t, minf(t * 2.5, 1.0), 4.0)
		drawn += 26.0 * exp(-after * 0.32) * sin(after * 0.95)
	return Vector4(facing.x, facing.y, drawn, 0.36)


# 无: she draws the whole wall in, and her arms throw it open. It goes out over the room and
# takes the colour with it, then closes round the target and stays there while the move resolves.
func drain_room() -> Vector4:
	for hand: Vector2 in [at_bone(palm), at_bone(left_palm)]:
		magic.draw_in(hand, cursor / 10.0, 8.0, 78.0, 6, 4.5, 1.5)
	var goal := target + Void.CHEST
	# Far enough to be past the target, whoever stands there.
	var far := goal.length() + Void.SEAL * 1.6
	var out := clampf((cursor - SPREAD + 1.0) / (PASSED - SPREAD + 1.0), 0.0, 1.0)
	var back := smoothstep(PASSED, SEALED - 0.8, cursor)
	if next_hit == 0 or sealing:
		if back <= 0.0:
			if out > 0.0:
				magic.drain(Vector2.ZERO, lerpf(WALL, far, 1.0 - pow(1.0 - out, 1.6)), smoothstep(0.0, 0.2, out), 1.0 - out)
		else:
			var breath := 3.0 * sin(clock * 5.0) * smoothstep(0.98, 1.0, back)
			var lock := exp(-maxf(waited, 0.0) * 7.0) if sealing else 0.0
			magic.drain(goal * back, lerpf(far, Void.SEAL, back) + breath - 9.0 * lock, 1.0, maxf(lock, 0.4 * back))
			magic.draw_in(goal, (cursor - PASSED) / (SEALED - PASSED), Void.SEAL, 420.0, 12, 8.0, 0.8)
	# In with the breath, out with the arms, and settling.
	var t := cursor - SPREAD
	var amount := -24.0 * smoothstep(0.5, 7.5, cursor) * (1.0 - smoothstep(8.0, SPREAD, cursor))
	if t > 0.0:
		amount = 26.0 * exp(-t * 0.3) * sin(t * 0.8)
	return Vector4(-1, 0, amount, 100.0)


# How far down the wall her hand has torn, as an angle.
func rip_at() -> float:
	return lerpf(RIP_FROM, RIP_TO, smoothstep(RIP, FREE, cursor))


# 削弱: her palm draws the wall in, and sweeping down tears a strip off it. The strip curls
# away from the top, comes free, and winds itself round the target.
func tear_strip() -> Vector4:
	var hand := at_bone(left_palm)
	var at := rip_at()
	var torn := smoothstep(RIP, FREE, cursor)
	magic.draw_in(hand, (cursor - 2.0) / 8.0, 8.0, 84.0, 7, 4.5, 1.5)
	# Her fingers through the air.
	var swipe := (cursor - RIP + 0.5) / 6.0
	if swipe > 0.0 and swipe < 1.0:
		for i in 3:
			var path := PackedVector2Array()
			for k in 17:
				path.append(Vector2.from_angle(lerpf(RIP_FROM, RIP_TO, k / 16.0)) * (124.0 + 21.0 * i))
			magic.brush.stroke(path, swipe * swipe, minf(torn + 0.06, 1.0), 6.0 - absf(i - 1.0) * 1.5, 0.9, 0.7, 0.7)
	if torn > 0.0 and (next_hit == 0 or sealing):
		var fly := clampf((cursor - FREE) / (BOUND - 0.8 - FREE), 0.0, 1.0)
		var from := peeled(at, torn)
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		var breath := 0.06 * sin(waited * 5.0) if sealing else 0.0
		for i in from.size():
			var s := i / (from.size() - 1.0)
			# The free end goes first and the rest runs after it.
			var u := smoothstep(0.0, 1.0, clampf(fly * 1.6 - 0.6 * (1.0 - s), 0.0, 1.0))
			var there := Void.coil(s, breath)
			var goal := target + Vector2(there.x, there.y)
			path.append(Void.Brush.bend(from[i], from[i].lerp(goal, 0.5) + Vector2(0, 90.0 - 190.0 * s), goal, u))
			depth.append(lerpf(1.0, there.z, smoothstep(0.75, 1.0, u)))
		if fly > 0.0:
			path = Void.Brush.smooth(path, roundi(24.0 * sin(fly * PI)))
		magic.strip(path, Void.STRIP_WIDTH * minf(torn * 2.5, 1.0), 1.0, 0.0, depth)
	# Drawn in under the palm, dragged along by the tear, and let go.
	var facing := Vector2.from_angle(at)
	var amount := -22.0 * smoothstep(3.0, 9.0, cursor) * (1.0 - smoothstep(RIP, RIP + 1.5, cursor))
	amount += 26.0 * sin(torn * PI)
	var t := cursor - FREE
	if t > 0.0:
		amount -= 24.0 * exp(-t * 0.3) * sin(t * 0.9)
	return Vector4(facing.x, facing.y, amount, 0.3)


# The strip between the tear at angle `at` (first) and its free end, `off` 0 lying on the
# wall and 1 curled away from it.
func peeled(at: float, off: float) -> PackedVector2Array:
	var points := PackedVector2Array()
	var step := WALL * (RIP_FROM - at) / (Void.COIL_POINTS - 1.0)
	var here := Vector2.from_angle(at) * WALL
	for i in Void.COIL_POINTS:
		points.append(here)
		var bend := lerpf(-1.0 / WALL, 1.0 / 130.0, smoothstep(0.0, 0.8, off))
		here += Vector2.from_angle(at + PI * 0.5 - bend * i * step) * step
	return points


# Where the strip is missing from the wall, closing from both ends once it is gone.
func torn_gap() -> Vector4:
	var at := rip_at()
	var half := (RIP_FROM - at) * 0.5
	var middle := Vector2.from_angle((RIP_FROM + at) * 0.5)
	var heal := smoothstep(BOUND + 4.0, BOUND + 15.0, cursor)
	return Vector4(middle.x, middle.y, maxf(half * (1.0 - heal), 0.001), 1.0 if half > 0.02 and heal < 1.0 else 0.0)


# 强化: she spreads her arms and folds her hands. The wall tightens with them, and layers of
# it come in from outside one after another, close round it, and are one with it once the
# move has resolved.
func wrap_up(delta: float) -> Vector4:
	var hands := (at_bone(palm) + at_bone(left_palm)) * 0.5
	magic.draw_in(hands, (cursor - 4.0) / 10.0, 10.0, 150.0, 9, 5.0, 1.2)
	magic.draw_in(Vector2.ZERO, (cursor - 2.0) / 10.0, WALL + 6.0, 390.0, 13, 8.0, 0.9)
	if next_hit > 0 and not sealing:
		let_go += delta
	var sunk := smoothstep(0.0, 0.55, let_go)
	# Out with her arms, in with her hands.
	var amount := 11.0 * smoothstep(0.0, 3.5, cursor) * (1.0 - smoothstep(3.5, 8.0, cursor)) - 12.0 * smoothstep(5.0, 11.0, cursor)
	amount *= exp(-let_go * 5.0) * cos(let_go * 13.0)
	for layer in LAYERS:
		var laid := clampf((cursor - layer.z + LAYING) / LAYING, 0.0, 1.0)
		if laid <= 0.0:
			continue
		var closed := 1.0 - pow(1.0 - laid, 2.4)
		var size := (WALL + amount) * lerpf(1.75, 1.0, closed) - 3.0
		var path := PackedVector2Array()
		var along := Vector2.from_angle(layer.x)
		for i in 61:
			# Its near half only, from edge to edge of the sphere, where it narrows out of sight.
			var turn := i / 60.0 * PI + 0.9 * (1.0 - closed)
			path.append((along * cos(turn) - along.orthogonal() * sin(turn) * layer.y) * size)
		magic.strip(path, 48.0 * (1.0 - 0.6 * sunk), 0.86 * minf(laid * 3.0, 1.0) * (1.0 - sunk), 0.0, PackedFloat32Array(), smoothstep(0.0, 0.8, laid))
		# It locks: a light runs its length and the wall takes it with a start.
		var since := (cursor - layer.z) / 6.0 if next_hit == 0 or layer.z < LAYERS[-1].z else maxf(waited, let_go) * 4.0
		if since > 0.0 and since < 1.0:
			magic.brush.stroke(path, since * 1.3 - 0.3, minf(since * 1.3, 1.0), 7.0, 1.0 - since * since, 0.7, 0.6)
			amount -= 6.0 * exp(-since * 5.0)
	return Vector4(-1, 0, amount, 100.0)


# Death: the wall starts at every jump of its cracks, swells, and is gone.
func shudder() -> Vector4:
	var amount := 9.0 * smoothstep(11.0, Shatter.BREAK, cursor)
	for jump: float in Shatter.JUMPS:
		var t := cursor - jump
		if t > 0.0:
			amount += 7.0 * exp(-t * 0.8) * cos(t * 1.9)
	return Vector4(-1, 0, amount, 100.0)
