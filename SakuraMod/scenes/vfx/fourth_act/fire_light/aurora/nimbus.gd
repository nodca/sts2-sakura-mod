extends MeshInstance2D
# The cloud she carries, grown large (nimbus.gdshader). hang() every frame; at `grown` 0 it is gone.


func _init():
	mesh = QuadMesh.new()
	mesh.size = Vector2(2.0, 1.0)
	material = ShaderMaterial.new()
	material.shader = preload("nimbus.gdshader")
	hide()


# `half` is half its width. `sunward` points from it to the sun.
func hang(at: Vector2, half: float, grown: float, part: float, clock: float, sunward: Vector2, alpha := 1.0):
	visible = grown > 0.01 and alpha > 0.01
	position = at
	scale = Vector2.ONE * half
	modulate.a = alpha
	material.set_shader_parameter("grown", grown)
	material.set_shader_parameter("part", part)
	material.set_shader_parameter("clock", clock)
	material.set_shader_parameter("sunward", sunward)
