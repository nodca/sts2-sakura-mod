extends MeshInstance2D
# The black moon Dark holds up in Eternal Night (eclipse.gdshader). hold() it every frame.

const REACH := 4.0


func _init():
	mesh = QuadMesh.new()
	mesh.size = Vector2.ONE * 2.0
	material = ShaderMaterial.new()
	material.shader = preload("eclipse.gdshader")
	material.set_shader_parameter("reach", REACH)
	hide()


func hold(at: Vector2, radius: float, open: float, clock: float):
	visible = radius > 1.0
	position = at
	scale = Vector2.ONE * radius * REACH
	material.set_shader_parameter("open", open)
	material.set_shader_parameter("clock", clock)
