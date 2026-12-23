extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const Claw := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/claw.gd")
const AFTERIMAGE := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/reflection.gdshader")
const HEIGHT := 7.6
const SCALE := 63.72
const RES := Vector2i(1120, 760)
const FEET := Vector2(0, 234)

# The pounce: crouch, spring, pass through the target, leave the screen beyond it, run back in
# from the other side and brake. It is out of sight from GONE to BACK and stands at LANDED.
const SPRING := 3.0
const RELEASE := 7
const GONE := 11.0
const BACK := 12.5
const LANDED := 22.0
# What draws the air along: bone, half width, in lilac (true) or mint.
const TRAILS := [["Plume.55", 25.0, true], ["Plume.28", 17.0, true], ["Ear.L.05", 9.0, false], ["Ear.R.05", 7.0, true],
	["Hind.L.06", 8.0, false], ["Fore.R.05", 6.0, false]]
# Frames whose silhouettes hang in the air for a moment.
const ECHOES := [3.8, 5.0, 6.1, 7.6]

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/Dash.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Dash/Skeleton3D")
var head := skeleton.find_bone("Head")
var jewel := skeleton.get_bone_global_rest(head).affine_inverse() * Vector3(-1.94, -1.195, 1.34)
var bones: Array[int] = []
var echoes: Array[Sprite2D] = []
var fur := ShaderMaterial.new()
var target := Vector2(-600, 0)
var clock := 0.0
var coat := Brush.new()
var air := Brush.new()
var spark := Brush.new()


func _ready():
	contacts["Pounce"] = [RELEASE]
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/ink.gdshader")
	fur.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/dash/fur.gdshader")
	fur.next_pass = ink
	skeleton.get_node("Vixen").material_override = fur
	for trail in TRAILS:
		bones.append(skeleton.find_bone(trail[0]))
	coat.tint = Claw.LILAC
	air.tint = Claw.MINT
	spark.tint = Claw.MINT
	for brush in [coat, air]:
		brush.show_behind_parent = true
		brush.dust = Color(0.70, 0.70, 0.92)
		add_child(brush)
	# Share the live texture; no extra render or texture readback for the silhouettes.
	for i in ECHOES.size():
		var echo := Sprite2D.new()
		echo.texture = view.get_texture()
		echo.material = ShaderMaterial.new()
		echo.material.shader = AFTERIMAGE
		echo.scale = Vector2.ONE * HEIGHT * SCALE / RES.y
		echo.show_behind_parent = true
		echo.hide()
		add_child(echo)
		echoes.append(echo)
	mount(model, RES, HEIGHT, SCALE)
	add_child(spark)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if action == "Hit" and clip == "Pounce" or not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
	return true


func finish():
	# With nobody left to hit it still runs its course instead of snapping home.
	limit = -1


func windup_delta(delta: float) -> float:
	return delta * (2.0 if fast_cast and clip == "Pounce" else 1.0)


# Seconds the cast waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, limit / FPS - 0.05) if clip == "Pounce" else -1.0


# Where the body is, off its resting place.
func flight(frame: float) -> Vector2:
	if clip != "Pounce":
		return Vector2.ZERO
	var crouch := Vector2(52, 6)
	# The body lies low in its picture: lift it to the target's waist.
	var strike := Vector2(target.x + 30.0, target.y - 95.0)
	if frame < SPRING:
		return crouch * smoothstep(0.0, SPRING, frame)
	if frame < RELEASE:
		var t := pow((frame - SPRING) / (RELEASE - SPRING), 1.5)
		return Brush.bend(crouch, Vector2(strike.x * 0.45, strike.y - 25.0), strike, t)
	if frame < BACK:
		return Brush.bend(strike, strike + Vector2(-420, 0), strike + Vector2(-1150, 95), (frame - RELEASE) / (GONE - RELEASE))
	var home := clampf((frame - BACK) / (LANDED - BACK), 0.0, 1.0)
	return Vector2(1150.0 * pow(1.0 - home, 2.2), -26.0 * absf(sin(home * PI * 2.0)) * (1.0 - home))


func tilt(frame: float) -> float:
	if clip != "Pounce":
		return 0.0
	return (0.20 * smoothstep(SPRING - 0.5, SPRING + 1.0, frame) - 0.36 * smoothstep(RELEASE - 1.0, GONE, frame)
		+ 0.16 * smoothstep(GONE, BACK, frame) - 0.09 * smoothstep(15.0, 18.0, frame) + 0.09 * smoothstep(19.0, 24.0, frame))


func pose(frame: float):
	super.pose(frame)
	body.position = flight(frame)
	body.rotation = tilt(frame)
	body.visible = clip != "Pounce" or frame < GONE or frame >= BACK
	fur.set_shader_parameter("charge", 0.58 * smoothstep(0, 3, frame) * (1.0 - smoothstep(RELEASE, 11, frame)) if clip == "Pounce" else 0.0)
	if clip == "Death":
		var scatter := smoothstep(15, 33, frame)
		fur.set_shader_parameter("scatter", scatter)
		fur.next_pass.set_shader_parameter("scatter", scatter)


func _process(delta: float):
	super(delta)
	clock += delta
	for brush in [coat, air, spark]:
		brush.wipe(clock)
	for i in echoes.size():
		var age: float = cursor - ECHOES[i]
		echoes[i].visible = clip == "Pounce" and age > 0.4 and age < 4.5
		if echoes[i].visible:
			echoes[i].position = flight(ECHOES[i])
			echoes[i].rotation = tilt(ECHOES[i])
			echoes[i].material.set_shader_parameter("strength", 0.62 * (1.0 - age / 4.5))
	if clip == "Pounce":
		gleam()
		stream(SPRING, GONE)
		stream(BACK, LANDED)
		kick_off()
	elif clip == "Death":
		scatter_fur()
	for brush in [coat, air, spark]:
		brush.done()


func joint(bone: int) -> Vector2:
	var p := skeleton.get_bone_global_pose(bone).origin
	return Vector2(p.x, -p.y) * SCALE


# The jewel on its brow catches the light as it crouches.
func gleam():
	var t := cursor / (SPRING + 1.5)
	if t >= 1.0:
		return
	var mark := skeleton.get_bone_global_pose(head) * jewel
	var at := body.position + (Vector2(mark.x, -mark.y) * SCALE).rotated(body.rotation)
	var reach := 62.0 * sin(t * PI)
	for i in 4:
		var way := Vector2.from_angle(i * PI * 0.5 + 0.2) * reach * (1.0 if i % 2 else 0.6)
		spark.stroke(PackedVector2Array([at, at + way]), 0.0, 1.0, 5.0, 1.0, 0.15, 0.0)


# Air torn along the way it has just come, between two frames of the clip.
func stream(from: float, to: float):
	var latest := minf(cursor, to)
	for i in TRAILS.size():
		var earliest := maxf(from, cursor - 3.4 - 0.5 * (i % 3))
		if latest - earliest < 0.05:
			continue
		var path := PackedVector2Array()
		for k in 25:
			var frame := lerpf(earliest, latest, k / 24.0)
			var sway := Vector2(0, 9.0 * sin(k * 0.45 + i * 2.0 - clock * 14.0) * (1.0 - k / 24.0))
			path.append(flight(frame) + joint(bones[i]).rotated(tilt(frame)) + sway)
		var speed := clampf(path[0].distance_to(path[24]) / 260.0, 0.0, 1.0)
		(coat if TRAILS[i][2] else air).stroke(path, 0.0, 1.0, TRAILS[i][1] * speed, 1.0, 0.86, 0.8, 0.3)


# Dust off the hind paws at the spring, and off the forepaws when it brakes.
func kick_off():
	var spring := (cursor - SPRING) / 9.0
	if spring > 0.0 and spring < 1.0:
		var run := 1.0 - pow(1.0 - spring, 2.2)
		for i in 3:
			var path := Brush.ground_gust(FEET + Vector2(70, -4 - 13 * i), 250.0 - 60.0 * i, 92.0 - 22.0 * i)
			(air if i == 1 else coat).stroke(path, run * 0.85 - 0.3 - 0.05 * i, run * 1.15, (13.0 - 3.0 * i) * (1.0 - smoothstep(0.3, 0.85, spring)), 1.0, 0.6, 0.6, 0.3)
		for i in 4:
			coat.puff(FEET + Vector2(90 + 190 * run * (0.4 + 0.2 * i), -12 - 20 * i * spring), 0.6 + run, 0.30 * (1.0 - spring), i * 1.7)
	var brake := (cursor - 16.0) / 9.0
	if brake > 0.0 and brake < 1.0:
		var run := 1.0 - pow(1.0 - brake, 2.0)
		var paws := Vector2(body.position.x - 150.0, FEET.y)
		for i in 2:
			var path := Brush.ground_gust(paws + Vector2(0, -4 - 12 * i), -170.0 + 50.0 * i, 66.0 - 18.0 * i)
			(air if i else coat).stroke(path, run * 0.85 - 0.3, run * 1.1, (10.0 - 3.0 * i) * (1.0 - smoothstep(0.3, 0.85, brake)), 1.0, 0.6, 0.6, 0.3, -1.0)
		for i in 3:
			coat.puff(paws + Vector2(-110 * run * (0.4 + 0.3 * i), -10 - 16 * i * brake), 0.5 + 0.7 * run, 0.26 * (1.0 - brake), i * 2.1)


# Death: tufts lift off the edge along which the fur dissolves and blow away.
func scatter_fur():
	# All of it is gone when the clip, and with it the body, ends.
	var fade := 1.0 - smoothstep(28.0, 35.5, cursor)
	for i in 22:
		var origin := Vector2(-168 + 18 * i, 121 + 37 * sin(i * 2.4))
		var start := 15.0 + 18.0 * inverse_smoothstep((origin.x / SCALE + 4.1) / 8.8)
		var t := (cursor - start) / (11.0 + i % 4)
		if t <= 0.0 or t >= 1.0:
			continue
		var side := 1.0 if i % 2 else -1.0
		var to := origin + Vector2(190 + 22 * (i % 5), -120 - 24 * (i % 6))
		var across := (to - origin).orthogonal().normalized() * 24.0 * side
		var path := PackedVector2Array()
		for k in 25:
			path.append(origin.lerp(to, k / 24.0) + across * sin(k / 24.0 * TAU * 1.1))
		(air if i % 3 == 0 else coat).stroke(path, t * 1.1 - 0.35, t * 1.2, (6.0 + 3.0 * (i % 3)) * fade * (1.0 - smoothstep(0.55, 1.0, t)), 1.0, 0.65, 0.5, 0.0, side)


func inverse_smoothstep(t: float) -> float:
	return 0.5 - sin(asin(1.0 - 2.0 * t) / 3.0)
