extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Dragon := preload("dragon/dragon.gd")
const Tide := preload("dragon/tide.gd")
const Surge := preload("dragon/flood.gd")
const SCALE := 56.0
const TIDAL_CONTACT := 17
const DRAGON_CONTACT := 29
const FLOOD_CONTACT := 19
# The floor she stands on, from the middle of her standee.
const FLOOR := 234.0
const DRAGONS: Array[String] = ["WaterDragon", "DragonEcho"]
const PORTRAIT := preload("res://SakuraMod/images/monsters/fourth_act/water/watery.png")
const PIGMENTS := preload("pigments.png")
# Only the external foam is baked. Each clip also carries Blender's material curves.
const SPRAY: SpriteFrames = preload("spray.res")

var model: Node3D = preload("Watery.glb").instantiate()
var skeleton: Skeleton3D = model.get_node("Watery/Skeleton3D")
var current := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var foam := Sprite2D.new()
var curves: PackedVector4Array
# Two, because an echo is called while the first is still breaking on its target.
var dragons: Array[Dragon] = [Dragon.new(), Dragon.new()]
var dragon := dragons[0]
var target := Vector2.ZERO
# Everyone the next move falls on, in room coordinates: their middles, and the floor under them.
var party := PackedVector2Array()
var ground := PackedVector2Array()
# One for each player TidalDraw falls on.
var tides: Array[Tide] = []
# What the dragons bend; everything of hers that lies behind her comes right after it.
var room := BackBufferCopy.new()
# The flood runs in front of her, so it bends a picture that has her in it.
var surge := Surge.new()
var front := BackBufferCopy.new()
# How much stored water the next echo is made of, 0 to 1.
var fill := 0.5


func _ready():
	contacts["TidalDraw"] = [TIDAL_CONTACT]
	contacts["WaterDragon"] = [DRAGON_CONTACT]
	contacts["DragonEcho"] = [13]
	contacts["Flood"] = [FLOOD_CONTACT]
	current.shader = preload("current.gdshader")
	ink.shader = preload("ink.gdshader")
	current.set_shader_parameter("portrait", PORTRAIT)
	current.set_shader_parameter("pigments", PIGMENTS)
	current.next_pass = ink
	skeleton.get_node("Undine").material_override = current
	mount(model, Vector2i(1088, 1360), 12.0, SCALE)
	foam.scale = Vector2.ONE * (12.0 * SCALE / 840.0)
	add_child(foam)
	# Her water bends whatever has been drawn so far, and coils behind her.
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	var behind: Array[Node2D] = [room, dragons[0], dragons[1]]
	for i in behind.size():
		behind[i].show_behind_parent = true
		add_child(behind[i])
		move_child(behind[i], i)
	front.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	front.hide()
	add_child(front)
	add_child(surge)


func _process(delta: float):
	var step := windup_delta(delta)
	for each in dragons:
		each.advance(delta * (2.0 if fast_cast else 1.0))
	for tide in tides:
		tide.advance(delta * (2.0 if fast_cast else 1.0))
	surge.advance(delta * (2.0 if fast_cast else 1.0))
	front.visible = surge.busy
	room.visible = (dragons as Array).any(func(each): return each.busy) or (tides as Array).any(func(each): return each.busy)
	if clip == "DragonEcho" and limit < 0 and cursor + step * FPS >= player.current_animation_length * FPS:
		# The optional second stroke ends exactly where the main cast starts to recover.
		var overflow := cursor + step * FPS - player.current_animation_length * FPS
		begin("WaterDragon")
		limit = -1
		pose(DRAGON_CONTACT)
		advance(overflow / FPS)
	else:
		advance(step)


# Sent before a move begins; a strike at several players goes for the middle of them.
func face(points: PackedVector2Array, feet: PackedVector2Array):
	party = points
	ground = feet


func store(share: float):
	fill = share


# TidalDraw took block from the player at `point`: `share` of a full load, 0 for none at all.
func draw_back(point: Vector2, share: float):
	var at := to_local(point)
	var nearest: Tide = null
	for tide in tides:
		if tide.busy and not tide.called and (nearest == null or tide.centre.distance_to(at) < nearest.centre.distance_to(at)):
			nearest = tide
	if nearest != null:
		nearest.draw(share)


# The flood brings home the water she had stored: `share` of a full reservoir.
func gather(share: float):
	if surge.busy:
		surge.gather(share)


func raise_tides(aim: Vector2):
	var points := PackedVector2Array([aim]) if party.is_empty() else party
	while tides.size() < points.size():
		var tide := Tide.new()
		tide.show_behind_parent = true
		add_child(tide)
		move_child(tide, room.get_index() + 1)
		tides.append(tide)
	for i in points.size():
		var at := to_local(points[i])
		tides[i].rise(at, to_local(ground[i]).y if i < ground.size() else FLOOR, points.size() <= 2)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	# A move that was called off takes its dragon with it. One that has bitten runs its course.
	if dragon.busy and dragon.loose < 0.0:
		dragon.leave()
	for tide in tides:
		if tide.busy and tide.struck < 0.0:
			tide.leave()
	if surge.busy and surge.struck < 0.0:
		surge.leave()
	if action == "Flood" and aim != Vector2.ZERO:
		target = to_local(aim)
		var points: Array[Vector2] = []
		for i in maxi(1, party.size()):
			points.append(Vector2(to_local(party[i]).x, to_local(ground[i]).y) if i < ground.size() else Vector2(target.x, FLOOR))
		surge.rise(points, FLOOR)
	if action == "TidalDraw" and aim != Vector2.ZERO:
		target = to_local(aim)
		raise_tides(aim)
	if action in DRAGONS and aim != Vector2.ZERO:
		var middle := aim
		if not party.is_empty():
			middle = Vector2.ZERO
			for point in party:
				middle += point / party.size()
		target = to_local(middle)
		dragon = dragons[1] if dragons[0].busy else dragons[0]
		dragon.rise(target, action == "DragonEcho", fill)
	return true


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	if clip in DRAGONS and dragon.busy:
		dragon.bite()
	if clip == "TidalDraw":
		for tide in tides:
			if tide.busy:
				tide.strike()
	if clip == "Flood" and surge.busy:
		surge.strike()
	return true


# A bigger dragon breaks a little wider, without burying whoever it hit.
func style_impact(effect: Node2D):
	if clip in DRAGONS and "size" in effect:
		effect.size = lerpf(1.0, dragon.girth / 46.0, 0.45)


func owns_travel() -> bool:
	return clip in DRAGONS


func pose(frame: float):
	super.pose(frame)
	if frame == 0.0:
		curves = SPRAY.get_meta(clip)
	var last := curves.size() - 1
	var index := mini(floori(frame), last)
	var state := curves[index].lerp(curves[mini(index + 1, last)], frame - index)
	current.set_shader_parameter("blink", state.x)
	current.set_shader_parameter("surge", state.y)
	current.set_shader_parameter("tide", state.z)
	current.set_shader_parameter("glint", state.w)
	current.set_shader_parameter("flow", frame / last + (0.5 if clip == "DragonEcho" else 0.0))
	ink.set_shader_parameter("tide", state.z)
	if clip in DRAGONS and dragon.busy and dragon.loose < 0.0:
		dragon.follow(frame / contacts[clip][0])
	if clip == "TidalDraw" and limit >= 0:
		for tide in tides:
			if tide.busy:
				tide.follow(frame / TIDAL_CONTACT)
	if clip == "Flood" and limit >= 0 and surge.busy:
		surge.follow(frame / FLOOD_CONTACT)
	foam.texture = SPRAY.get_frame_texture(clip, mini(roundi(frame), last))


func cast_contact() -> float:
	return limit / FPS if limit >= 0 else -1.0
