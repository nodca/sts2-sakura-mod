extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const DIVE_HIT := 13
const LIFT := 10
const REST := {"Idle": "Grounded", "Hit": "GroundHit", "Death": "GroundDeath"}
# Combat pixels per model unit. The feet are 4.9 units below centre, on the stage floor.
const SCALE := 234.0 / 4.9
const FEET := Vector2(0, 234)

# The dive: draw back and up, swoop through the target, leave past it, and glide home from
# the other side of the screen. It is out of sight from GONE to BACK and stands at LANDED.
const DRAW_BACK := Vector2(70, -130)
const SWOOP := 7
const GONE := 18.0
const BACK := 18.5
const LANDED := 29.0
# A thrown feather leaves the wing this many frames before it cuts.
const THROW := 6.0

# Wingtips that draw the air along: bone, half width, seconds it lingers.
const TIPS := [["Primary1.R.17", 8.0, 0.42], ["Primary1.L.09", 10.0, 0.46], ["Primary4.L.09", 5.0, 0.32]]
const WIND := Vector2(215, -14)

var grounded := false
var target := Vector2(-600, 0)
var carry := Vector2.ZERO
var skeleton: Skeleton3D
var tips: Array[int] = []
var trails: Array[Dictionary] = []
var back := Brush.new()
var front := Brush.new()
var clock := 0.0
var streaming := 0.0
var traced := 0.0


func _ready():
	contacts["HighAttack"] = [10, 20, 30]
	contacts["Dive"] = [DIVE_HIT]
	contacts["Takeoff"] = [LIFT]
	var model := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/fly/Fly.glb").instantiate()
	skeleton = model.get_node("Fly/Skeleton3D")
	for tip in TIPS:
		tips.append(skeleton.find_bone(tip[0]))
		trails.append({"points": PackedVector2Array(), "ages": PackedFloat32Array(), "last": Vector2.ZERO})
	back.show_behind_parent = true
	add_child(back)
	mount(model, Vector2i(1024, 1024), 11.2, SCALE)
	add_child(front)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if action == "Hit" and (limit >= 0 or clip in ["Dive", "Takeoff"]):
		return false
	var animation: String = REST.get(action, action) if grounded else action
	carry = body.position
	if not super.begin(animation, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
	# The shared clock stops and hides both death variants under the Death cue.
	if action == "Death":
		clip = action
	traced = 0.0
	return true


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	if clip == "Dive":
		grounded = true
	elif clip == "Takeoff":
		grounded = false
	return true


func finish():
	# Dive resolves even if the attack had no remaining target. Keep the
	# recovery playing through touchdown rather than restarting at Idle.
	if clip == "Dive" and limit >= 0:
		grounded = true
		limit = -1
	else:
		super.finish()


func windup_delta(delta: float) -> float:
	if clip in ["Dive", "Takeoff"]:
		return delta * (2.0 if fast_cast else 1.0)
	return super.windup_delta(delta)


# Seconds the cast waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, limit / FPS - 0.05) if clip in ["Dive", "HighAttack"] else -1.0


func pose(frame: float):
	super.pose(frame)
	body.position = flight(frame)
	body.rotation = tilt(frame)
	body.visible = clip != "Dive" or frame < GONE or frame >= BACK


# Where the body is, off its resting place.
func flight(frame: float) -> Vector2:
	var at := carry * (1.0 - smoothstep(0, 10, frame))
	if clip == "Dive":
		var strike := target + Vector2(40, -30)
		if frame < SWOOP:
			at += DRAW_BACK * smoothstep(0, SWOOP, frame)
		elif frame < DIVE_HIT:
			var t := pow((frame - SWOOP) / (DIVE_HIT - SWOOP), 1.5)
			at = Brush.bend(DRAW_BACK, Vector2(strike.x * 0.42, strike.y + 46), strike, t)
		elif frame < GONE:
			var t := (frame - DIVE_HIT) / (GONE - DIVE_HIT)
			at = Brush.bend(strike, strike + Vector2(-420, -30), strike + Vector2(-1000, -330), t)
		else:
			var t := clampf((frame - GONE) / (LANDED - GONE), 0.0, 1.0)
			at = Brush.bend(Vector2(980, -430), Vector2(240, -20), Vector2.ZERO, 1.0 - pow(1.0 - t, 2.0))
	elif clip == "HighAttack":
		at.x -= 64.0 * (smoothstep(6, 10, frame) - smoothstep(31, 46, frame))
		# Every throw kicks the body back up off the air it pushes.
		for hit in contacts["HighAttack"]:
			at += Vector2(20, -20) * smoothstep(hit - 2, hit + 1, frame) * (1.0 - smoothstep(hit + 1, hit + 7, frame))
	return at


func tilt(frame: float) -> float:
	if clip != "Dive":
		return 0.0
	return (0.16 * smoothstep(0, 6, frame) - 0.40 * smoothstep(6, 9, frame) + 0.52 * smoothstep(12, 16, frame)
		- 0.28 * smoothstep(GONE, LANDED, frame))


func _process(delta: float):
	super(delta)
	clock += delta
	trace(delta)
	paint()


# In a move, air streams off the wingtips; hovering leaves none. Points are laid where a tip has been and blown downwind.
func trace(delta: float):
	var wrapped := clip == "Dive" and traced < BACK and cursor >= BACK
	var blow := WIND * (0.25 if clip == "Dive" else 1.0)
	var streams := clip == "HighAttack" or clip == "Takeoff" and not grounded or clip == "Dive" and cursor < LANDED - 2
	streaming = move_toward(streaming, 1.0 if streams else 0.0, delta * 3.5)
	for i in tips.size():
		var trail := trails[i]
		var bone := skeleton.get_bone_global_pose(tips[i]).origin
		var tip := Vector2(bone.x, -bone.y) * SCALE
		var points: PackedVector2Array = trail["points"]
		var ages: PackedFloat32Array = trail["ages"]
		if wrapped or not body.visible and cursor >= BACK:
			points.clear()
			ages.clear()
		var life: float = TIPS[i][2] * (0.8 if clip == "Dive" else 1.0)
		for k in points.size():
			ages[k] += delta
			points[k] += (blow + Vector2(0, 46 * sin(ages[k] * 7.0 + i * 2.0))) * delta
		while not ages.is_empty() and ages[0] > life:
			ages.remove_at(0)
			points.remove_at(0)
		# The swoop covers hundreds of pixels a frame: lay its curve, not a chord.
		var steps := 5 if clip == "Dive" and not wrapped and cursor > traced else 1
		if body.visible:
			for k in range(1, steps + 1):
				var frame := lerpf(traced, cursor, float(k) / steps)
				points.append((trail["last"] as Vector2).lerp(tip, float(k) / steps).rotated(tilt(frame)) + flight(frame))
				ages.append(delta * (1.0 - float(k) / steps))
		trail["last"] = tip
		trail["points"] = points
		trail["ages"] = ages
	traced = cursor


func paint():
	back.wipe(clock)
	front.wipe(clock)
	var rush := smoothstep(SWOOP, SWOOP + 3, cursor) if clip == "Dive" else 0.0
	for i in tips.size():
		back.stroke(Brush.smooth(trails[i]["points"].duplicate(), 12), 0.0, 1.0, TIPS[i][1] * (1.0 + 1.9 * rush) * streaming, 1.0, 0.72, 0.75, 0.3 * rush)
	match clip:
		"HighAttack":
			throw_feathers()
		"Dive":
			gather(cursor / 9.0, body.position)
			front.sweep_ground(FEET, (cursor - LANDED + 1.0) / 6.0, 190.0)
		"Takeoff":
			lift_off()
	back.done()
	front.done()


# Drawing back for the dive winds three coils of air into the body.
func gather(t: float, centre: Vector2):
	if t >= 1.0:
		return
	for i in 3:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 25:
			var turn := k / 24.0
			var angle := i * TAU / 3.0 + turn * 4.4 + t * 2.0
			var radius := lerpf(300.0, 60.0, turn)
			path.append(centre + Vector2(cos(angle) * radius, sin(angle) * radius * 0.42 + (i - 1) * 34))
			depth.append(sin(angle))
		for layer in [back, front]:
			layer.stroke(path, t * 1.35 - 0.45, t * 1.3, 11.0, 1.0, 0.6, 0.6, 0.0, 1.0, depth, 1.0 if layer == front else -1.0)


# Every beat of HighAttack throws a feather of wind that arrives with its hit.
func throw_feathers():
	var hits: Array = contacts["HighAttack"]
	for n in hits.size():
		var t: float = (cursor - (hits[n] - THROW)) / THROW
		if t <= 0.0 or t >= 1.0:
			continue
		var last: bool = n == hits.size() - 1
		for side in ([-1.0, 1.0] if last else [1.0 if n == 0 else -1.0]):
			var from := body.position + Vector2(-90, -96 * side)
			var way := Brush.curve(from, from.lerp(target, 0.5) + Vector2(0, -150 * side), target)
			var at := Brush.bend(way[0], from.lerp(target, 0.5) + Vector2(0, -150 * side), way[24], t)
			var heading := (Brush.bend(way[0], from.lerp(target, 0.5) + Vector2(0, -150 * side), way[24], t + 0.02) - at).normalized()
			var span := lerpf(50.0, 132.0 if last else 112.0, smoothstep(0.0, 0.6, t))
			var across := heading.orthogonal().rotated(0.32 * side)
			var blade := Brush.curve(at - across * span - heading * span * 0.5, at + heading * span * 0.55,
				at + across * span - heading * span * 0.5)
			front.stroke(blade, 0.0, 1.0, span * 0.34, 1.0, 0.5, 0.0, 0.7, -1.0)
			front.stroke(way, t - 0.42, t - 0.03, 7.0, 0.9, 0.75, 0.7)
			for k in [-1.0, 1.0]:
				var wake := PackedVector2Array()
				for p in way:
					wake.append(p + across * k * span * 0.55)
				front.stroke(wake, t - 0.3, t - 0.08, 2.6, 0.8, 0.8, 0.4)


# Air coils up around the body from the ground and carries it off, with a few loose feathers.
func lift_off():
	var pull := cursor / LIFT
	for i in 3:
		var path := PackedVector2Array()
		var depth := PackedFloat32Array()
		for k in 37:
			var turn := k / 36.0
			var angle := i * TAU / 3.0 + turn * 7.6
			var radius := lerpf(205.0, 105.0, turn) * (1.0 + 0.25 * sin(turn * PI))
			path.append(FEET + Vector2(cos(angle) * radius, sin(angle) * radius * 0.26 - 12 - turn * 470))
			depth.append(sin(angle))
		var t := (cursor - 1.0 - i * 2.0) / 20.0
		for layer in [back, front]:
			layer.stroke(path, t * 1.5 - 0.46, t * 1.3, 13.0 - i * 2.0, 1.0 - smoothstep(0.8, 1.0, t), 0.62, 0.6, 0.2, -1.0, depth,
				1.0 if layer == front else -1.0)
	front.sweep_ground(FEET, (cursor - LIFT + 2.0) / 15.0, 260.0)
	for i in 8:
		var life := (cursor - LIFT + 3.0 - i * 0.5) / 20.0
		if life <= 0.0 or life >= 1.0:
			continue
		var angle := i * 2.4 + life * 5.0
		var rise := 1.0 - pow(1.0 - life, 2.4)
		var at := FEET + Vector2(cos(angle) * (90 + 120 * life), -30 - (190 + 42 * (i % 4)) * rise + 90 * life * life + sin(angle) * 26)
		(front if sin(angle) > 0.0 else back).feather(at, angle * 0.7 + i, 0.30 + 0.05 * (i % 3), minf(1.0, pull) * (1.0 - smoothstep(0.65, 1.0, life)), cos(life * 9.0 + i))
