extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const Grove := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/wood/grove.gd")
const RootSnare := preload("res://SakuraMod/scenes/vfx/fourth_act/earth/wood/root_snare.gd")
const CURVES := preload("curves.json")
# Where the roots leave her train, and the floor.
const HEM := Vector2(-190, 232)
const FEET := 234.0
# Frames the roots stay after the hit.
const LINGER := 13.0

var surface := ShaderMaterial.new()
var ink := ShaderMaterial.new()
var leaves: MeshInstance3D
# Where the target's body is, and how firmly its roots will hold (RootSnare.tier).
var target := Vector2(-900, 0)
var tier := 0
# How far the roots have run out to it, and how far they have gone under again. An attack sets
# the first; they leave by the clock, whatever clip follows.
var reach := 0.0
var sunk := 0.0
var over := Grove.new()
var behind := Grove.new()
var floor_roots := Grove.new()
# Laid out from the floor under the target, like the impact scene.
var grip := Grove.new()


func _ready():
	contacts["TwiningStrike"] = [20]
	contacts["VitalSprout"] = [33]
	var model := preload("Wood.glb").instantiate()
	var skeleton := model.get_node("Wood/Skeleton3D")
	surface.shader = preload("canopy.gdshader")
	surface.set_shader_parameter("portrait", preload("res://SakuraMod/images/monsters/fourth_act/wood/wood.png"))
	surface.set_shader_parameter("pigments", preload("pigments.png"))
	# Loose leaves share the palette, but not the body's dissolve or enlarged ink shell.
	leaves = skeleton.get_node("Loose leaves")
	leaves.material_override = surface.duplicate()
	ink.shader = preload("ink.gdshader")
	surface.next_pass = ink
	skeleton.get_node("Dryad").material_override = surface
	# 200 portrait pixels per Blender unit at the fourth-act standee scale.
	mount(model, Vector2i(1088, 1360), 12.0, 200.0 * 0.28)
	body.position.y = -24.0 # Keep the train above the health bar without moving the hitbox.
	add_child(over)
	add_child(behind)
	move_child(behind, 0)
	behind.show_behind_parent = true
	# What crosses the room passes before whoever stands there.
	for layer in [floor_roots, grip]:
		layer.z_index = 1
		add_child(layer)


func pose(frame: float):
	super.pose(frame)
	leaves.visible = clip == "Death"
	var keys: Array = CURVES.data[clip]
	var i := mini(floori(frame), keys.size() - 1)
	var j := mini(i + 1, keys.size() - 1)
	for channel in 3:
		var value := lerpf(keys[i][channel], keys[j][channel], frame - i)
		var param: String = ["blink", "bloom", "autumn"][channel]
		surface.set_shader_parameter(param, value)
		if param == "autumn":
			ink.set_shader_parameter(param, value)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if not super.begin(action, aim):
		return false
	if aim != Vector2.ZERO:
		target = to_local(aim)
	if action == "TwiningStrike":
		reach = 0.0
		sunk = 0.0
	return true


# The next strike's grip, told by the monster before it casts.
func thicken(strength: int):
	tier = clampi(strength, 0, RootSnare.COUNT.size() - 1)


# Seconds the strike waits: up to the held frame, less the native pre-hit wait.
func cast_contact() -> float:
	return maxf(0.0, limit / FPS - 0.05) if clip == "TwiningStrike" else -1.0


func contact(index: int) -> bool:
	if not super.contact(index):
		return false
	# The impact scene takes over from here within the same frame.
	paint()
	return true


func style_impact(effect: Node2D):
	if effect is RootSnare:
		effect.tier = tier


func _process(delta: float):
	super._process(delta)
	if clip == "TwiningStrike" and cursor < contacts[clip][0] + LINGER:
		reach = maxf(reach, smoothstep(7.0, 15.0, cursor))
	elif reach > 0.0:
		sunk = move_toward(sunk, 1.0, delta / 0.35)
		if sunk >= 1.0:
			reach = 0.0
	paint()


func paint():
	for layer in [behind, over, floor_roots, grip]:
		layer.wipe()
	grip.position = Vector2(target.x, FEET)
	var goal := Vector2(target.x + 186.0, FEET)
	floor_roots.burrow(HEM + Vector2(20, -10), goal + Vector2(-10, -12), reach, sunk, 4, 62.0, 13.0, 5)
	floor_roots.burrow(HEM, goal + Vector2(0, 8), reach, sunk, 5, 48.0, 17.0, 11)
	if clip == "TwiningStrike" and limit >= 0:
		# As she lifts her hand they come up round its legs, and wait for her fist.
		var out := smoothstep(13.0, 19.0, cursor)
		grip.snare(RootSnare.COUNT[tier], RootSnare.LOOSE * out, 0.0, RootSnare.HEIGHT[tier], RootSnare.THICK[tier])
		grip.clods(Vector2(0, 4), (cursor - 13.0) / FPS, 10, 520.0, 13.0, 150.0, 1)
	elif clip == "VitalSprout":
		shelter()
	for layer in [behind, over, floor_roots, grip]:
		layer.done()


# Young branches rise with her hand and arch over before her, a second cloak held at arm's
# length; on the contact their leaves are all open and catch the light, and later they let go.
# Foot, bend and tip from her feet, thickness, and the frame it breaks ground.
const SHOOTS := [
	[Vector2(-300, 6), Vector2(-470, -230), Vector2(-300, -400), 9.0, 15.0],
	[Vector2(-150, -2), Vector2(-420, -300), Vector2(-176, -545), 12.0, 12.0],
	[Vector2(-240, 10), Vector2(-400, -190), Vector2(-226, -330), 10.0, 14.0],
	[Vector2(-196, 16), Vector2(-300, -110), Vector2(-196, -214), 8.0, 17.0],
]
const PAIRS := 7


func shelter():
	var gone := smoothstep(47.0, 60.0, cursor)
	var since: float = (cursor - contacts[clip][0]) / FPS
	var gleam := 1 if since >= 0.0 and since < 0.20 else 0
	for n in SHOOTS.size():
		var it: Array = SHOOTS[n]
		var start: float = it[4]
		var foot: Vector2 = Vector2(0, FEET) + it[0]
		var broken := smoothstep(start - 1.0, start + 3.0, cursor) * (1.0 - gone)
		var grown := smoothstep(start, 30.0 + n, cursor) * (1.0 - gone)
		over.tear(foot, 34.0 * broken, n)
		if grown > 0.03:
			var sway := Vector2(7.0 * sin(cursor * 0.16 + n), 0.0)
			var whole := Grove.bend(foot, Vector2(0, FEET) + it[1], Vector2(0, FEET) + it[2] + sway, 41)
			shoot(whole, grown, it[3], start, n, gleam)
		over.heap(foot + Vector2(0, 3), 26.0 * broken, n)
	over.flurry(Vector2(-300, FEET - 300.0), since, 12, 260.0, 50.0, 1.1, 2, Vector2(50, 130))
	over.flurry(Vector2(-300, FEET - 240.0), (cursor - 45.0) / FPS, 16, 150.0, 56.0, 0.75, 9, Vector2(110, 200))


func shoot(whole: PackedVector2Array, grown: float, thick: float, start: float, n: int, gleam: int):
	var path := whole.slice(0, maxi(3, ceili(41 * grown)))
	var widths := PackedFloat32Array()
	for j in path.size():
		widths.append(thick * (1.0 - 0.72 * j / 40.0) * minf(1.0, 0.45 + (path.size() - j) * 0.14))
	over.root(path, widths, [Grove.LEAVES[0][0], Grove.LEAVES[1][0], Grove.LEAVES[2][1]])
	# Leaves in pairs up the stem and one at its tip.
	for k in PAIRS * 2 + 1:
		var s := 0.20 + 0.80 * (k >> 1) / PAIRS
		var at := mini(roundi(s * 40.0), 40)
		if at >= path.size() - 1 and grown < 1.0 and s < 1.0:
			break
		var falls := 43.0 + 7.0 * (1.0 - s)
		var open := smoothstep(0.0, 7.0, cursor - start - s * (29.0 - start)) * (1.0 - smoothstep(falls, falls + 6.0, cursor))
		var stem := whole[maxi(at - 1, 0)].direction_to(whole[at])
		var side := (1.0 if k % 2 else -1.0) if s < 1.0 else 0.0
		var way := stem.rotated(side * lerpf(0.2, 1.05 - 0.30 * s, open) + 0.05 * sin(cursor * 0.3 + k + n))
		var tone := (1 if side < 0.0 else 2) - (1 if n == 0 else 0) + gleam
		over.leaf(whole[at], way, (104.0 - 26.0 * absf(s - 0.45) * 2.0) * open, tone, 1.0, 0.16 * side)
