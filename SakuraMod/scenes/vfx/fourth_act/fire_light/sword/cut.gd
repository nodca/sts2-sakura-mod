extends Node2D
# Where the Sword went through. Origin: the middle of a target. The line stands for a moment before
# the picture knows it has been cut; then it gapes, slips and closes on a burning seam.
# Her rig sets `heat` and `angle` (style_impact), so the gash lies along the arc that made it.

const Steel := preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/steel.gd")
const HALF := 380.0

# Half the length of the cut, how long it stands before it opens, how long it stays open.
@export var reach := 270.0
@export var pause := 0.10
@export var open := 0.16
@export var angle := 2.45

var heat := 0.0
var age := 0.0
var room := BackBufferCopy.new()
var gash := MeshInstance2D.new()
var sparks := Steel.new()


func _ready():
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(room)
	gash.mesh = QuadMesh.new()
	gash.mesh.size = Vector2.ONE * HALF * 2.0
	gash.material = ShaderMaterial.new()
	gash.material.shader = preload("res://SakuraMod/scenes/vfx/fourth_act/fire_light/sword/wound.gdshader")
	gash.material.set_shader_parameter("half_size", HALF)
	gash.material.set_shader_parameter("angle", angle)
	gash.material.set_shader_parameter("long_", length())
	gash.material.set_shader_parameter("wide", lerpf(12.0, 21.0, heat) * reach / 270.0)
	Steel.paint(gash.material, heat)
	add_child(gash)
	add_child(sparks)
	paint()


func _process(delta: float):
	age += delta
	paint()


func length() -> float:
	return minf(reach * lerpf(1.0, 1.3, heat), HALF)


func paint():
	var since := age - pause
	var shut := pause + open + 0.14
	var gape := smoothstep(0.0, 0.05, since) * (1.0 - smoothstep(open, open + 0.14, since))
	gash.material.set_shader_parameter("run", clampf(0.45 + age / 0.05, 0.0, 1.0))
	gash.material.set_shader_parameter("gape", gape)
	gash.material.set_shader_parameter("slip", lerpf(20.0, 38.0, heat) * smoothstep(0.0, 0.04, since) * (1.0 - smoothstep(open - 0.02, open + 0.10, since)))
	gash.material.set_shader_parameter("seam", 1.0 - smoothstep(shut + 0.06, shut + lerpf(0.14, 0.42, heat), age))
	sparks.wipe()
	var along := Vector2.from_angle(angle)
	var half := length()
	# The first touch: the edge flashes at the far end of its run.
	sparks.glint(along * half * 0.86, lerpf(70.0, 120.0, heat) * sin(PI * clampf(age / 0.15, 0.0, 1.0)), 0.4, heat)
	burst(since, along, half)
	if heat > 0.0:
		embers(since, along, half)
	sparks.done()


# Splinters of light leave both lips as it opens, most of them the way the blade went.
func burst(since: float, along: Vector2, half: float):
	for i in int(lerpf(14.0, 34.0, heat)):
		var life := lerpf(0.16, 0.34, Steel.chance(i, 1.0))
		var k := since / life
		if k <= 0.0 or k >= 1.0:
			continue
		var side := 1.0 if i % 2 else -1.0
		var way := (along * lerpf(0.25, 1.5, Steel.chance(i, 2.0)) + along.orthogonal() * side).normalized()
		var from := along * half * lerpf(-0.75, 0.7, Steel.chance(i, 3.0))
		var far := lerpf(70.0, 230.0, Steel.chance(i, 4.0)) * lerpf(0.8, 1.25, heat)
		var gone := 1.0 - pow(1.0 - k, 2.6)
		sparks.splinter(from + way * far * gone, way, lerpf(34.0, 80.0, Steel.chance(i, 5.0)) * (1.0 - k), 4.2 * (1.0 - k * 0.6), heat)


# Hot, it bleeds drops of steel that fall and shrink.
func embers(since: float, along: Vector2, half: float):
	for i in int(20.0 * heat):
		var born := 0.02 + 0.16 * Steel.chance(i, 6.0)
		var life := lerpf(0.35, 0.62, Steel.chance(i, 7.0))
		var k := (since - born) / life
		if k <= 0.0 or k >= 1.0:
			continue
		var time := k * life
		var speed := Vector2(lerpf(-170.0, 170.0, Steel.chance(i, 8.0)), lerpf(-260.0, 20.0, Steel.chance(i, 9.0)))
		var at := along * half * lerpf(-0.6, 0.6, Steel.chance(i, 10.0)) + speed * time + Vector2(0, 620.0 * time * time)
		var fall := (speed + Vector2(0, 1240.0 * time)).normalized()
		sparks.splinter(at, fall, 24.0 * (1.0 - k * 0.7), 3.6 * (1.0 - k), heat)
