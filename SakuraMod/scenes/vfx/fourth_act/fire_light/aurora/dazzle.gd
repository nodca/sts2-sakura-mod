extends Node2D
# Light's Radiance. Origin: the middle of a target. The flash bleaches it down to its lines, then
# the sun stays in the eye as a blot of light, which folds up into the Glare it puts in the hand.

const Corona := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/corona.gd")
const Shafts := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/shafts.gd")
const Sol := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/sol.gd")
const BLIND := 0.34
const FOLD := 0.52
const GONE := 1.12

var age := 0.0
var burst := Corona.new()
var white := Shafts.new()
var sparks := Sol.new()
var blot := MeshInstance2D.new()


func _ready():
	blot.mesh = QuadMesh.new()
	blot.mesh.size = Vector2.ONE * 2.0
	blot.material = ShaderMaterial.new()
	blot.material.shader = preload("afterimage.gdshader")
	burst.lay()
	for each in [white, burst, blot, sparks]:
		add_child(each)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	for each in [white, sparks]:
		each.wipe()
	var out := 1.0 - smoothstep(0.05, BLIND, age)
	var leap := 1.0 - pow(1.0 - clampf(age / 0.09, 0.0, 1.0), 3.0)
	white.pool(Vector2.ZERO, 330.0 * lerpf(0.6, 1.0, leap), 1.0, 1.5 * out)

	var seen := smoothstep(0.12, 0.30, age) * (1.0 - smoothstep(GONE - 0.22, GONE, age))
	var fold := smoothstep(FOLD, FOLD + 0.16, age)
	var sink := smoothstep(FOLD + 0.10, GONE, age)
	blot.visible = seen > 0.0
	blot.position = Vector2(5.0 * sin(age * 11.0) * (1.0 - fold), -90.0 + 70.0 * fold + 190.0 * sink * sink)
	blot.scale = Vector2.ONE * lerpf(lerpf(190.0, 140.0, smoothstep(0.15, FOLD, age)), 84.0, fold)
	blot.rotation = 0.10 * fold
	blot.material.set_shader_parameter("fold", fold)
	blot.material.set_shader_parameter("power", seen)

	# Its rays shrink to those of the blot and go in as it folds.
	burst.blaze(blot.position, lerpf(48.0, 42.0, leap * (1.0 - out)), lerpf(1.1, 1.7 * leap, out) * (1.0 - fold), age + 7.0, 1.0 - fold, 1.0, 0.7)

	sparks.motes(Vector2.ZERO, age - 0.02, 16, Vector2(120, 150), 70.0, 15.0, 0.6, 5)
	for each in [white, sparks]:
		each.done()
