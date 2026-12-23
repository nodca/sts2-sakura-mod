extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const RELEASE := 10
const SCALE := 49.0
const HEIGHT := 12.6
const RES := Vector2i(960, 1260)
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/wind/sleep.png")
const Dust := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/dust.gd")

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/Sleep.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Sleep/Skeleton3D")
var moon := skeleton.find_bone("Moon")
var trail := PackedVector2Array()
var release_point := Vector2.ZERO
var dream := ShaderMaterial.new()
var target := Vector2(-600, 0)
var clock := 0.0
var veil := Dust.new()


func _ready():
	contacts["Lullaby"] = [RELEASE]
	var ink := ShaderMaterial.new()
	ink.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/ink.gdshader")
	dream.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/wind/sleep/dream.gdshader")
	dream.set_shader_parameter("portrait", PORTRAIT)
	dream.next_pass = ink
	skeleton.get_node("Dreamer").material_override = dream
	mount(model, RES, HEIGHT, SCALE)
	add_child(veil)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
	return true


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# In instant mode the blend only settles after contact's final advance(0).
	release_point = moon_position()
	trail.append(release_point)
	return true


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		trail.clear()
	var shine := 0.0
	if clip == "Lullaby":
		shine = smoothstep(3, RELEASE, frame) * (1.0 - smoothstep(14, 24, frame))
		# Trace the actual wand arc, including the blend out of the hovering pose.
		if frame < RELEASE:
			var p := moon_position()
			if trail.is_empty() or p.distance_to(trail[-1]) > 4.0:
				trail.append(p)
	elif clip == "Death":
		for paint in [dream, dream.next_pass]:
			paint.set_shader_parameter("scatter", scattered(frame))
	dream.set_shader_parameter("sparkle", 0.75 * shine)


func moon_position() -> Vector2:
	var p := skeleton.get_bone_global_pose(moon).origin
	return Vector2(p.x, -p.y) * SCALE


# Death: the share of her, from the feet up, that has turned to powder.
func scattered(frame: float) -> float:
	return smoothstep(17.0, 40.0, frame)


func _process(delta: float):
	super(delta)
	clock += delta
	veil.wipe(clock)
	if clip == "Lullaby":
		draw_veil()
		let_go()
	elif clip == "Death":
		fall_asleep()
	veil.done()


# The veil hangs from the arc her wand has drawn.
func draw_veil():
	var gone := smoothstep(0.0, 9.0, cursor - RELEASE)
	if trail.size() < 3 or gone >= 1.0:
		return
	var path := PackedVector2Array()
	for i in trail.size():
		var along := (trail[mini(i + 1, trail.size() - 1)] - trail[maxi(i - 1, 0)]).normalized()
		path.append(trail[i] + along.orthogonal() * -20.0 * (1.0 - float(i) / trail.size()))
	path = Dust.smooth(path, 2)
	veil.stroke(path, gone, 1.0, 40.0 * smoothstep(2.0, 8.0, cursor) * (1.0 - 0.6 * gone), 1.0, 0.7, 0.7, 0.0, 1.0)
	for i in 5:
		var j := 2 + i * 3
		if j < trail.size():
			veil.falling_star(trail[j] + Vector2(26, 0), Vector2(14, 60), (cursor - 2.0 - 1.4 * i) / 13.0, 13.0 + 3.0 * (i % 2), i)


# At the top of the arc the moon flares and the powder drifts off to whoever is to sleep.
func let_go():
	var t := cursor - RELEASE
	if t < 0.0:
		return
	var bloom := t / 9.0
	if bloom < 1.0:
		var swell := 1.0 - pow(1.0 - bloom, 2.4)
		veil.crescent(release_point, 34.0 + 62.0 * swell, -0.5 * swell, 0.40 * (1.0 - bloom), Dust.CREAM, 0.0)
		veil.star(release_point, 58.0 * sin(PI * pow(bloom, 0.45)))
	# Over the target's shoulder, where the veil on their head takes over.
	var reach := (target + Vector2(110, -190) - release_point) * 0.95
	for i in 4:
		var u := (t - 1.2 * i) / 15.0
		if u <= 0.0 or u >= 1.0:
			continue
		var run := 1.0 - pow(1.0 - u, 1.7)
		var path := PackedVector2Array()
		for k in 33:
			var s := k / 32.0
			path.append(release_point + reach * s * (1.0 - 0.10 * i) + Vector2(0, 30.0 * sin(s * 5.5 + i * 1.7) * s + (i - 1.5) * 44.0 * s - 46.0 * sin(s * PI)))
		veil.stroke(path, run * 0.95 - 0.38, run * 1.08, (31.0 - 4.0 * i) * (1.0 - smoothstep(0.5, 1.0, u)), 1.0, 0.7, 0.8, 0.0, 1.0 if i % 2 else -1.0)
	for i in 10:
		veil.falling_star(release_point + reach * (0.06 + 0.085 * i) + Vector2(0, 34.0 * sin(i * 2.4) - 30), Vector2(-46, 96),
			(t - 1.2 * i) / 16.0, 12.0 + 4.0 * (i % 3), i)


# Death: she turns to powder from the feet up; the moon of her wand is the last to go out.
func fall_asleep():
	var fade := 1.0 - smoothstep(40.0, 47.0, cursor)
	for i in 14:
		var share := (i + 0.5) / 14.0
		var start := 17.0 + 23.0 * unsmooth(share)
		var t := (cursor - start) / 13.0
		if t <= 0.0 or t >= 1.0:
			continue
		var side := 1.0 if i % 2 else -1.0
		var from := Vector2(14.0 + side * (18.0 + 9.0 * (i % 4)), lerpf(200.0, -205.0, share))
		var path := PackedVector2Array()
		for k in 25:
			var s := k / 24.0
			path.append(from + Vector2(210.0 * s * s + side * 34.0 * sin(s * 5.0), -230.0 * s))
		veil.stroke(path, t * 0.85 - 0.35, t * 1.25, (18.0 + 5.0 * (i % 3)) * fade * (1.0 - smoothstep(0.5, 1.0, t)), 1.0, 0.65, 0.85, 0.0, side)
		veil.falling_star(from, Vector2(46.0, -120.0), t * 0.9, 11.0 + 4.0 * (i % 3), i)
	var last := clampf((cursor - 34.0) / 13.0, 0.0, 1.0)
	if last > 0.0 and last < 1.0:
		var at := moon_position() + Vector2(0, -34.0 * last)
		veil.crescent(at, lerpf(17.0, 32.0, smoothstep(0.0, 0.35, last)) * (1.0 - smoothstep(0.45, 0.68, last)), -0.4 * last)
		veil.star(at + Vector2(6, 0), 40.0 * smoothstep(0.55, 0.72, last) * (1.0 - smoothstep(0.75, 1.0, last)))


func unsmooth(t: float) -> float:
	return 0.5 - sin(asin(1.0 - 2.0 * t) / 3.0)
