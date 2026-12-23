extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"
# One of Libra's pans: the moon, or the sun if the standee says so (`pan` = "sun"). It hangs from the beam
# as a pendulum. The moon strikes as a pendulum's blade that sweeps through the players; the sun
# runs its long ray through them.

const Gold := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/gold.gd")
const Crash := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/crash.gd")
const Shards := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/shards.gd")
const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const ARC := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/arc.gdshader")
const VARIANTS := ["moon", "sun"]
const HIT := 16
# Its fall: it meets the deck, and goes to pieces.
const LAND := 8.0
const BREAK := 13.0
const FINE := 4
# Pixels to a unit, as large as the pans were painted.
const MOON := 92.0
const SUN := 84.0
# From the middle of the hitbox to the disc of the sun, whose long ray reaches the other way.
const DISC := Vector2(70.6, 0)
# How far the picture of the sun is shifted to have room for that ray, in units.
const ASIDE := 1.9
const RADIUS := 228.0
const LANCE := 3.78 * SUN
# From the beam down to the pans.
const LINE := 355.0

# Where the crescent goes, off its place or off what it strikes: drawn back, through, and past the last one.
const BACK := Vector2(-88, -112)
const THROUGH := Vector2(-6, -176)
const PAST := Vector2(205, -262)
# The long ray stops this far behind its target.
const DEEP := 74.0

var model: Node3D = preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/libra/LibraPan.glb").instantiate()
var skeleton: Skeleton3D
var gold := Gold.new()
var sun := false
var target := Vector2.ZERO
var farthest := Vector2.ZERO
# Turned from its rest by hanging on a line, clockwise, in radians.
var sway := 0.0
var speed := 0.0
var clock := 0.0
# Seconds spent waiting for the blow to land.
var held := 0.0
# The deck, in the room.
var deck := INF
var drop := Vector2.ZERO
var carried := 0.0
var crash := Crash.new()
var shards := Shards.new()
# The moon's and the lance's bones during Weigh, FINE times a frame.
var turns := PackedFloat32Array()
var reaches := PackedFloat32Array()
var arc := MeshInstance2D.new()
var light := Steel.new()


func _ready():
	contacts["Weigh"] = [HIT]
	sun = get_parent().get_meta("pan", "moon") == "sun"
	clock = 2.0 if sun else 0.0
	skeleton = model.find_children("*", "Skeleton3D")[0]
	for part: MeshInstance3D in model.find_children("*", "MeshInstance3D"):
		if (part.name == "Moon") == sun:
			part.queue_free()
		else:
			gold.dress(part, Vector3.ZERO)
	arc.mesh = ArrayMesh.new()
	arc.material = ShaderMaterial.new()
	arc.material.shader = ARC
	add_child(arc)
	if sun:
		model.position.x = ASIDE
		mount(model, Vector2i(1280, 960), 7.9, SUN)
	else:
		mount(model, Vector2i(840, 840), 6.0, MOON)
	add_child(light)
	add_child(crash)
	crash.show_behind_parent = true
	move_child(crash, 0)
	add_child(shards)
	survey()
	begin("Idle")


func survey():
	player.play("Weigh", 0.0)
	for i in int(player.current_animation_length * FPS) * FINE + 1:
		player.seek(float(i) / FPS / FINE)
		player.advance(0.0)
		turns.append(turned())
		reaches.append(moved("Lance").x.length())
	# The crescent goes more than half round.
	for i in range(1, turns.size()):
		turns[i] = turns[i - 1] + angle_difference(turns[i - 1], turns[i])


# What the clip has done to a bone since its rest, along the axes of the picture.
func moved(bone: String) -> Basis:
	var i := skeleton.find_bone(bone + "Pivot")
	return skeleton.get_bone_global_pose(i).basis * skeleton.get_bone_global_rest(i).basis.inverse()


# How far the clip has rolled the moon, clockwise as the room sees it.
func turned() -> float:
	var up := moved("Moon").y
	return atan2(up.x, up.y)


static func at(samples: PackedFloat32Array, frame: float) -> float:
	var k := clampf(frame * FINE, 0.0, samples.size() - 1.001)
	return lerpf(samples[int(k)], samples[int(k) + 1], k - int(k))


func face(points: PackedVector2Array, _feet: PackedVector2Array):
	farthest = Vector2.ZERO
	for point in points:
		var there := to_local(point)
		if farthest == Vector2.ZERO or absf(there.x) > absf(farthest.x):
			farthest = there


func begin(action: String, aim := Vector2.ZERO) -> bool:
	# Thorns must not stop a pan on its way through the room.
	if action == "Hit":
		speed += 0.5 if sun else -0.5
		if clip == "Weigh":
			return false
	if action == "Death" and clip != "Death":
		drop = body_place()
	if not super.begin(action, aim):
		return false
	if action == "Weigh":
		target = to_local(aim) if aim != Vector2.ZERO else Vector2.ZERO
		if farthest == Vector2.ZERO:
			farthest = target
	return true


# The beam above it moved: `push` radians a second, clockwise.
func nudge(push: float):
	speed += push


# The height of the deck in the room.
func stand_over(y: float):
	deck = y


func _process(delta: float):
	clock += delta
	held = held + delta if limit >= 0 and cursor >= limit else 0.0
	swing(minf(delta, 0.1))
	super._process(delta)
	if clip != "Death" or is_processing():
		hang()


# The frame of its way through the room. Waiting for the blow it does not stop dead, but creeps on.
func on_the_way() -> float:
	return cursor + 0.7 * (1.0 - exp(-held * 7.0))


# A damped pendulum, as in the Blender study.
func swing(left: float):
	var beat := 4.45 if sun else 4.85
	while left > 0.0:
		var step := minf(left, 1.0 / 120.0)
		speed -= (beat * beat * sin(sway) + 0.73 * beat * speed) * step
		sway = clampf(sway + speed * step, -0.24, 0.24)
		left -= step


# How much it hangs freely rather than being swung.
func loose() -> float:
	if clip == "Death":
		return 0.0
	return 1.0 - smoothstep(0.0, 8.0, cursor) * (1.0 - smoothstep(30.0, 40.0, cursor)) if clip == "Weigh" else 1.0


func lean() -> float:
	return (sway + deg_to_rad(1.5) * sin(clock * 1.45)) * loose() + pointing()


# The sun turns until its long ray looks at the target.
func pointing() -> float:
	if not sun or clip != "Weigh" or target == Vector2.ZERO:
		return 0.0
	return atan2(DISC.y - farthest.y, DISC.x - farthest.x) * smoothstep(3.0, 12.0, cursor) * (1.0 - smoothstep(24.0, 36.0, cursor))


# The middle of the crescent or of the disc.
func body_place() -> Vector2:
	var angle := (sway + deg_to_rad(1.5) * sin(clock * 1.45)) * loose()
	var hanging := Vector2(-sin(angle), cos(angle) - 1.0) * LINE
	return (DISC if sun else Vector2.ZERO) + hanging + travel(on_the_way()) + Vector2(0, carried)


func travel(frame: float) -> Vector2:
	if clip == "Death":
		return Vector2.ZERO
	if clip != "Weigh" or target == Vector2.ZERO:
		return Vector2.ZERO
	return lunge(frame) if sun else sweep(frame)


func sweep(frame: float) -> Vector2:
	if frame <= 9.5:
		return BACK * smoothstep(0.0, 9.0, frame)
	var through := target + THROUGH
	if frame <= HIT:
		var k := pow(inverse_lerp(9.5, HIT, frame), 1.7)
		return BACK.bezier_interpolate(BACK + Vector2(40, 250), through + Vector2(-330, 60), through, k)
	var past := Vector2(maxf(farthest.x, target.x), target.y) + PAST
	if frame <= 21.0:
		var k := 1.0 - pow(1.0 - inverse_lerp(HIT, 21.0, frame), 2.0)
		return through.bezier_interpolate(through + Vector2(110, -20), past + Vector2(-40, 50), past, k)
	var home := smoothstep(21.0, 37.0, frame)
	return past.bezier_interpolate(past + Vector2(-260, 230), Vector2(150, 90), Vector2.ZERO, home)


# The lance reaches far; the disc makes up the rest, and recoils before and after.
func lunge(frame: float) -> Vector2:
	var way := (farthest - DISC).normalized()
	var thrust := (farthest - DISC).length() + DEEP - LANCE * at(reaches, HIT)
	var back := -way * 62.0
	if frame <= 13.0:
		return back * smoothstep(2.0, 11.0, frame)
	if frame <= HIT:
		return back.lerp(way * thrust, pow(inverse_lerp(13.0, HIT, frame), 1.5))
	return way * thrust * (1.0 - smoothstep(20.0, 33.0, frame))


# Where the line is tied: the back of the crescent, or the sun's bearing behind its disc.
func hook() -> Vector2:
	if sun:
		return to_global(body_place())
	return to_global(body_place() + Vector2(0, -RADIUS + 3.0).rotated(lean() + turned()))


func centre() -> Vector2:
	return to_global(body_place())


# Shows the pan where it hangs now.
func hang():
	var place := body_place()
	if clip == "Death":
		place = fall(cursor)
	body.position = place + (Vector2(-ASIDE * SUN, 0) if sun else Vector2.ZERO)
	model.rotation.z = -lean()
	# Crossing the players, it passes in front of them.
	z_index = 1 if clip == "Weigh" and cursor > 10.0 and cursor < 22.0 else 0
	gold.put("place", Vector3(place.x, -place.y, 0.0) / 100.0 + Vector3(5.97 if sun else -6.29, -1.77, 0.24))
	draw_light()


# The line snaps: it drops to the deck and jars once.
func fall(frame: float) -> Vector2:
	var floor_ := to_deck()
	var y := lerpf(drop.y, floor_, pow(clampf(frame / LAND, 0.0, 1.0), 2.0))
	if frame > LAND:
		y -= 13.0 * sin(PI * clampf((frame - LAND) / 3.5, 0.0, 1.0))
	return Vector2(drop.x, y)


# How far down from the middle of the hitbox the pan meets the deck.
func to_deck() -> float:
	return maxf(to_local(Vector2(0, deck)).y - RADIUS, drop.y) if is_finite(deck) else drop.y + 90.0


# LibraVisualController moves it with the beam: by pixels, and by a share of the way to the deck.
func carry(pixels: float, share: float):
	carried = lerpf(pixels, to_deck(), share)


# It strikes the deck where it is.
func land(how_hard: float):
	crash.strike(body_place() * Vector2(1, 0) + Vector2(0, to_deck() + RADIUS), how_hard, 0.25 if sun else 0.0)


func pose(frame: float):
	var before := cursor
	super.pose(frame)
	if clip != "Death" or frame < LAND:
		return
	if before < LAND:
		land(1.0)
		shards.cut(view.get_texture(), Vector2(view.size) * body.scale, body.to_local(crash.global_position) * body.scale)
	elif before > LAND:
		# From here on it is this one picture that breaks.
		view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	shards.position = fall(frame) + (Vector2(-ASIDE * SUN, 0) if sun else Vector2.ZERO)
	shards.cracked = maxf(inverse_lerp(LAND, BREAK, frame), 0.001)
	shards.flown = (frame - BREAK) / FPS if frame >= BREAK else -1.0
	shards.deck = crash.position.y - shards.position.y
	body.visible = false
	shards.queue_redraw()


func draw_light():
	light.wipe()
	arc.visible = false
	if clip == "Weigh" and target != Vector2.ZERO:
		if sun:
			draw_thrust()
		else:
			draw_sweep()
	elif clip == "Death" and cursor < LAND and not sun: # hers hangs behind the disc
		draw_line_end()
	light.done()


# The torn end of its line, streaming after it.
func draw_line_end():
	var from := to_local(hook()) - body_place() + fall(cursor)
	var points := PackedVector2Array()
	for k in 9:
		var u := k / 8.0
		points.append(from + Vector2(sin(u * 7.0 + cursor * 1.3) * 16.0 * u, -115.0 * u * (0.4 + 0.6 * cursor / LAND)))
	light.line(points, Color("533724"), 6.0)
	light.line(points, Color("e8b94f"), 3.0)
	if cursor < 4.0:
		light.glint(points[8], 90.0 * (1.0 - cursor / 4.0), 0.4, 0.25)


# The middle of the crescent's edge, on the way it takes through the room.
func edge(frame: float) -> Vector2:
	return sweep(frame) + Vector2(-RADIUS * 0.86, 0).rotated(at(turns, frame))


func draw_sweep():
	var gone := smoothstep(19.0, 26.0, cursor)
	arc.visible = cursor > 11.0 and gone < 1.0
	if not arc.visible:
		return
	const CUTS := 40
	var head := minf(on_the_way(), 21.0)
	var vertices := PackedVector2Array()
	var uvs := PackedVector2Array()
	for k in CUTS + 1:
		var u := float(k) / CUTS
		var frame := lerpf(10.5, head, u)
		var middle := sweep(frame)
		var out := (edge(frame) - middle).normalized()
		var wide := 118.0 * pow(sin(PI * pow(u, 0.8) * 0.93 + 0.02), 0.7)
		for v in [0.0, 1.0]:
			vertices.append(middle + out * (RADIUS - wide * (1.0 - v)))
			uvs.append(Vector2(u, v))
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_TEX_UV] = uvs
	arc.mesh.clear_surfaces()
	arc.mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLE_STRIP, arrays)
	arc.material.set_shader_parameter("spent", gone)
	Steel.paint(arc.material, 0.0)


# A gleam gathers on the drawn-back point; run out, it tears streaks of daylight along its way.
func draw_thrust():
	var way := (farthest - DISC).normalized()
	var tip := body_place() + way * LANCE * at(reaches, cursor)
	const WARM := 0.25
	if cursor > 11.0 and cursor < 16.0:
		light.glint(tip, 105.0 * sin(PI * inverse_lerp(11.0, 16.0, cursor)), 0.3 + cursor * 0.05, WARM)
	var k := inverse_lerp(13.6, 21.0, cursor)
	if k <= 0.0 or k >= 1.0:
		return
	for i in 9:
		var off := (i - 4) * 13.0 + 6.0 * (Steel.chance(i, 1.0) - 0.5)
		var long_ := lerpf(150.0, 430.0, Steel.chance(i, 2.0)) * (1.0 - k)
		var from := tip - way * (60.0 + 250.0 * Steel.chance(i, 3.0) + 160.0 * k) + way.orthogonal() * off
		light.splinter(from, way, long_, 5.5 * (1.0 - k), WARM)


func cast_contact() -> float:
	return windup_seconds() - 1.0 / FPS if clip == "Weigh" else -1.0
