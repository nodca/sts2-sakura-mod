extends MeshInstance2D
# One sun's corona (corona.gdshader). blaze() every frame; at `open` 0 it is not there.

const REACH := 4.0


func _init():
	mesh = QuadMesh.new()
	mesh.size = Vector2.ONE * 2.0
	material = ShaderMaterial.new()
	material.shader = preload("corona.gdshader")
	material.set_shader_parameter("reach", REACH)
	hide()


# Lying on the floor, or behind a head, it has no rim, and it is all gold.
func lay(inside := 0.35):
	material.set_shader_parameter("inside", inside)
	material.set_shader_parameter("pale", Color(1.0, 0.80, 0.42))


# `day` is how bright it is behind it, from 0 (Judgment's dusk) to 1.
func blaze(at: Vector2, radius: float, open: float, clock: float, power := 1.0, squash := 1.0, day := 0.0):
	visible = open > 0.01 and power > 0.01
	position = at
	scale = Vector2(1.0, squash) * radius * REACH
	material.set_shader_parameter("open", open)
	material.set_shader_parameter("power", power)
	material.set_shader_parameter("clock", clock)
	material.set_shader_parameter("cover", day)
