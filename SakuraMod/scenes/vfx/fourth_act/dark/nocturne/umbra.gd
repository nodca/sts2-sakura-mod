extends Node2D
# The moon's shadow on somebody (umbra.gdshader). The rig sends it out and the impact scene holds it,
# so change its size and place here only. It redraws what it falls on, and so needs the screen as it
# was drawn so far.

const REACH := 2.6
# Over a target: its radius, and its middle from the target's own.
const RADIUS := 326.0
const OVER := Vector2(0, -48)
# How far its corona stands open when the blow lands.
const AJAR := 0.16

var room := BackBufferCopy.new()
var disc := MeshInstance2D.new()


func _init():
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(room)
	disc.mesh = QuadMesh.new()
	disc.mesh.size = Vector2.ONE * 2.0
	disc.material = ShaderMaterial.new()
	disc.material.shader = preload("umbra.gdshader")
	disc.material.set_shader_parameter("reach", REACH)
	add_child(disc)
	hide()


func fall(at: Vector2, radius: float, open: float, clock: float, power := 1.0):
	visible = power > 0.01 and radius > 1.0
	position = at
	disc.scale = Vector2.ONE * radius * REACH
	tell("open", open)
	tell("clock", clock)
	tell("power", power)


func tell(what: String, value: Variant):
	disc.material.set_shader_parameter(what, value)
