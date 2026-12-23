extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Water := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/water.gd")
const FloodCrash := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/flood_crash.gd")
const Downpour := preload("res://SakuraMod/scenes/vfx/fourth_act/water/rain/downpour_splash.gd")
const SCALE := 56.0
# The effects are laid out in room units, in which her feet are here.
const FEET := Vector2(0, 234)
# Idle, Hit and Death keep the drops and ribbons drawn with them in Blender. Every clip's
# metadata follows the Blender material keys (blink, pearl, release).
const SPRAY: SpriteFrames = preload("spray.res")
var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var drops := Sprite2D.new()
var curves: PackedVector3Array
var skeleton: Skeleton3D
var chalice := -1
# Where the target stands, in room units.
var prey := Vector2(-610, 0)
var rear := Water.new()
var near := Water.new()
var air := Water.new()


func _ready():
	contacts["Downpour"] = [19]
	contacts["CloudCover"] = [17]
	contacts["Flood"] = [30]
	var model := preload("Rain.glb").instantiate()
	skeleton = model.get_node("Rain/Skeleton3D")
	chalice = skeleton.find_bone("Chalice")
	surface.shader = preload("rain.gdshader")
	surface.set_shader_parameter("portrait", preload("pigment.png"))
	surface.set_shader_parameter("ramps", preload("ramps.png"))
	surface.set_shader_parameter("lashes", preload("lashes.png"))
	ink.shader = preload("ink.gdshader")
	surface.next_pass = ink
	model.get_node("Rain/Skeleton3D/Nimbus").material_override = surface
	# Wide enough for her reach on Flood.
	mount(model, Vector2i(1360, 1360), 12.0, SCALE)
	drops.scale = Vector2.ONE * (12.0 * SCALE / 840.0)
	add_child(rear)
	move_child(rear, 0)
	# mount() has put the body behind its parent, so whatever waits behind her must be too.
	rear.show_behind_parent = true
	add_child(near)
	add_child(drops)
	# What crosses the room passes before whoever stands there.
	air.z_index = 1
	add_child(air)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		prey = to_local(aim)
	return true


# Seconds an attack waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, limit / FPS - 0.05) if clip in ["Downpour", "Flood"] else -1.0


func pose(frame: float):
	super.pose(frame)
	# Counter the low dip on Flood without pushing the idle wings into the top HUD.
	body.position.y = -62.0
	if clip == "Flood":
		body.position.y -= 20.0 * (smoothstep(26.0, 32.0, frame) - smoothstep(37.0, 45.0, frame))
	# She rides before her own wave.
	body.z_index = 2 if clip == "Flood" else 0
	drops.position = body.position
	if frame == 0.0:
		curves = SPRAY.get_meta(clip)
	var last := curves.size() - 1
	var i := mini(floori(frame), last)
	var state := curves[i].lerp(curves[mini(i + 1, last)], frame - i)
	surface.set_shader_parameter("blink", curves[i].x)
	surface.set_shader_parameter("pearl", state.y)
	surface.set_shader_parameter("release", state.z)
	ink.set_shader_parameter("release", state.z)
	drops.texture = SPRAY.get_frame_texture(clip, mini(roundi(frame), last)) if SPRAY.has_animation(clip) else null
	if is_node_ready():
		paint(frame)


func paint(frame: float):
	rear.wipe()
	near.wipe()
	air.wipe()
	match clip:
		"Downpour": downpour(frame)
		"CloudCover": cloud_cover(frame)
		"Flood": flood(frame)
	rear.done()
	near.done()
	air.done()


# The heart of rain between her palms.
func heart() -> Vector2:
	var at := skeleton.get_bone_global_pose(chalice).origin
	return Vector2(at.x, -at.y) * SCALE + body.position


# x, y, radius of the cloud that comes to stand over the target.
const NIMBUS := [
	[-178, 10, 46], [-122, -18, 62], [-52, -44, 78], [30, -48, 82], [108, -22, 66], [176, 8, 48], [-90, 26, 52], [-12, 30, 58], [68, 28, 54]
]


# She lifts the heart of rain; it streams up into a cloud over the target, which bursts.
func downpour(frame: float):
	var t := frame / FPS
	var from := heart() + Vector2(-10, -30)
	var over := Vector2(prey.x, FEET.y + Downpour.CLOUD_Y - 20.0)
	var bend := Vector2(lerpf(from.x, over.x, 0.35), over.y - 60.0)
	for i in 15:
		var u := (frame - 7.0 - 0.55 * i) / 7.0
		if u > 0.0 and u < 1.0:
			var at := from.bezier_interpolate(from + Vector2(0, -190), bend, over, u)
			var next := from.bezier_interpolate(from + Vector2(0, -190), bend, over, u + 0.02)
			air.drop(at + Vector2(0, 16.0 * sin(i * 2.6)), next - at, 26.0 + 16.0 * absf(sin(i * 1.7)))
	var cloud: Array[Vector3] = []
	for i in NIMBUS.size():
		var it: Array = NIMBUS[i]
		var late := (i * 4) % 9
		var grown := clampf((frame - 7.0 - 0.7 * late) / 6.0, 0.0, 1.0)
		var size := 1.0 + 2.2 * pow(grown - 1.0, 3.0) + 1.2 * pow(grown - 1.0, 2.0)
		# It draws itself in before it bursts, and is rained out afterwards.
		size *= 1.0 + 0.10 * smoothstep(13.0, 18.0, frame) - 0.16 * smoothstep(18.0, 20.0, frame)
		size *= 1.0 - smoothstep(34.0 + 0.5 * late, 40.0 + 0.5 * late, frame)
		cloud.append(Vector3(over.x + it[0] * lerpf(0.15, 1.0, grown), over.y - 20.0 + it[1] * grown + 4.0 * sin(t * 6.0 + i), it[2] * size))
	# The blow has left the cloud when her hands come down.
	var fall := clampf((frame - 15.5) / 3.5, 0.0, 1.0)
	if fall > 0.0 and frame < contacts["Downpour"][0]:
		air.column(Vector2(over.x, FEET.y + Downpour.CLOUD_Y), Vector2(over.x, lerpf(FEET.y + Downpour.CLOUD_Y, FEET.y, fall * fall)), Downpour.WIDTH * (0.5 + 0.5 * fall), t, 0.0, 1.0)
	air.puffs(cloud, Water.CLOUD, 3.0, over.y - 6.0)


# Cloud rolls in round her and closes; it stays below her face and her UI stays over it.
func cloud_cover(frame: float):
	var t := frame / FPS
	var shut := smoothstep(14.0, 18.0, frame) - smoothstep(18.0, 23.0, frame)
	for layer in [rear, near]:
		var bank: Array[Vector3] = []
		for i in 19:
			var turn := i * TAU / 19.0 + 0.5 * t
			var front := sin(turn) > -0.1
			if front != (layer == near):
				continue
			var late := 6.0 * (1.0 + cos(i * TAU / 19.0))
			var come := smoothstep(2.0 + 0.4 * late, 12.0 + 0.4 * late, frame)
			var gone := smoothstep(30.0 + 0.5 * late, 40.0 + 0.7 * late, frame)
			var reach := lerpf(290.0, 176.0, come) + 40.0 * gone - 16.0 * shut
			var size := (40.0 + 26.0 * absf(sin(i * 2.7))) * come * (1.0 - gone) * (1.0 + 0.16 * shut)
			var at := Vector2(-22.0 + cos(turn) * reach, FEET.y - 62.0 + sin(turn) * 34.0 + 5.0 * sin(t * 5.0 + i))
			bank.append(Vector3(at.x, at.y, size))
			if i % 2:
				bank.append(Vector3(at.x + 14.0, at.y - size * (0.8 if front else 1.1), size * (0.66 if front else 0.80)))
		bank.sort_custom(func(a: Vector3, b: Vector3): return a.y < b.y)
		layer.puffs(bank, Water.CLOUD, 2.8)
	near.gleam(Vector2(-120, FEET.y - 130.0), 90.0 * sin(PI * clampf((frame - 16.0) / 5.0, 0.0, 1.0)), 0.3)


# The sea stands up behind her, goes over the room and is handed to FloodCrash.
func flood(frame: float):
	if frame >= contacts["Flood"][0]:
		return
	var t := frame / FPS
	var rise := smoothstep(3.0, 18.0, frame)
	var go := pow(clampf((frame - 17.0) / 13.0, 0.0, 1.0), 1.55)
	var at := Vector2(lerpf(lerpf(260.0, 120.0, rise), prey.x + FloodCrash.CREST, go), FEET.y)
	var height := lerpf(600.0 * rise, FloodCrash.HEIGHT, go)
	air.wave(at, height, lerpf(0.10 + 0.30 * rise, FloodCrash.CURL, smoothstep(0.0, 1.0, go)), t, lerpf(1.15, FloodCrash.TAIL, go), 0.6 * (1.0 - smoothstep(0.1, 0.7, go)))
	# Water runs to it over the floor, and spray flies off the crest.
	for i in 9:
		var u := fposmod(t * 2.2 + i * 0.381, 1.0)
		var there := smoothstep(1.0, 6.0, frame) * (1.0 - go)
		air.drop(at + Vector2(-60.0 - 330.0 * (1.0 - u) * (1.0 if i % 3 else -1.0), -6.0 - 40.0 * u * u), Vector2(1.0 if i % 3 else -1.0, -0.4 * u), 30.0 * there * sin(PI * u))
	for i in 8:
		var u := fposmod(t * 2.6 + i * 0.618, 1.0)
		air.drop(at + Vector2(-height * (0.1 + 0.45 * u), -height * (1.0 + 0.10 * sin(PI * u) + 0.05 * (i % 3)) + 130.0 * u * u), Vector2(-1.0, 1.4 * u - 0.5), 30.0 * smoothstep(8.0, 16.0, frame) * (1.0 - u))
