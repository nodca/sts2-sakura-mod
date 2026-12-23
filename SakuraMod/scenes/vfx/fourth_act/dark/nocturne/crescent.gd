extends Node2D
# Dark's Nightfall. Origin: the middle of a target. The moon the rig threw goes through and leaves
# a crescent slit with the night behind it; the picture slips along the cut and closes again.

const Night := preload("res://SakuraMod/scenes/vfx/fourth_act/dark/nocturne/night.gd")
const HALF := 300.0
# The way the cut runs, from upper right to lower left.
const ANGLE := PI - 0.72
const OVER := Vector2(0, -30)

var age := 0.0
var room := BackBufferCopy.new()
var cut := MeshInstance2D.new()
var sparks := Night.new()


func _ready():
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(room)
	cut.mesh = QuadMesh.new()
	cut.mesh.size = Vector2.ONE * HALF * 2.0
	cut.position = OVER
	cut.material = ShaderMaterial.new()
	cut.material.shader = preload("cut.gdshader")
	cut.material.set_shader_parameter("half_size", HALF)
	cut.material.set_shader_parameter("angle", ANGLE)
	add_child(cut)
	add_child(sparks)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	var gape := smoothstep(0.0, 0.07, age) * (1.0 - smoothstep(0.20, 0.52, age))
	cut.material.set_shader_parameter("run", clampf(0.35 + age / 0.05, 0.0, 1.0))
	cut.material.set_shader_parameter("gape", maxf(gape, 0.25 if age < 0.05 else 0.0))
	cut.material.set_shader_parameter("slip", 17.0 * smoothstep(0.02, 0.08, age) * (1.0 - smoothstep(0.24, 0.36, age)))
	cut.visible = age < 0.52
	sparks.wipe()
	var along := Vector2.from_angle(ANGLE)
	# Stars fall out of the slit along its whole length.
	for i in 18:
		var born := 0.03 + 0.10 * i / 18.0
		var life := 0.35 + 0.35 * Night.chance(i, 1.0)
		var k := (age - born) / life
		if k <= 0.0 or k >= 1.0:
			continue
		var from := OVER + along * lerpf(-215.0, 215.0, (i + Night.chance(i, 2.0)) / 18.0)
		var out := along * 70.0 + along.orthogonal() * lerpf(-120.0, 120.0, Night.chance(i, 3.0))
		sparks.star(from + out * (1.0 - pow(1.0 - k, 3.0)) + Vector2(0, 60.0 * k * k),
				(12.0 + 14.0 * Night.chance(i, 4.0)) * sin(PI * pow(k, 0.5)), i + age * 3.0)
	# The blade's edge flashes at the end of its run.
	sparks.star(OVER + along * 225.0, 74.0 * sin(PI * clampf(age / 0.16, 0.0, 1.0)), 0.3)
	sparks.done()
