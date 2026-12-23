extends Sprite2D
# A window on 3D water, painted flat over the room by water.gdshader. One unit of its world is
# one unit of the parent's space: x and y as on screen, z towards the viewer.

const DEPTH := 2000.0
const KNOTS := 48

var view := SubViewport.new()
var camera := Camera3D.new()
var shape := ShaderMaterial.new()
var water: Node3D = preload("Dragon.glb").instantiate()
var crowns: Array[Projection] = [Projection(), Projection()]
var lives := Vector2.ZERO
var pools: Array[Vector4] = [Vector4.ZERO, Vector4.ZERO]
var age := 0.0
# Picture pixels per room unit.
var detail := 0.8


func _init():
	shape.shader = preload("shape.gdshader")
	for mesh: MeshInstance3D in water.find_children("*", "MeshInstance3D", true, false):
		mesh.material_override = shape
		# The shader places every vertex, so the mesh's own bounds mean nothing.
		mesh.custom_aabb = AABB(Vector3.ONE * -DEPTH * 2.0, Vector3.ONE * DEPTH * 4.0)
	water.get_node("Flood").hide()
	view.transparent_bg = true
	view.own_world_3d = true
	view.msaa_3d = Viewport.MSAA_4X
	view.add_child(water)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.near = 1.0
	camera.far = DEPTH * 2.0
	view.add_child(camera)
	add_child(view)
	material = ShaderMaterial.new()
	material.shader = preload("water.gdshader")
	close()


func open(area: Rect2):
	view.size = Vector2i(area.size * detail)
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	texture = view.get_texture()
	position = area.get_center()
	scale = Vector2.ONE / detail
	camera.position = Vector3(position.x, -position.y, DEPTH)
	camera.size = area.size.y
	camera.current = true
	show()


# Holds no picture worth its memory while nothing is showing.
func close():
	hide()
	view.render_target_update_mode = SubViewport.UPDATE_DISABLED
	view.size = Vector2i(2, 2)


func flow(delta: float):
	age += delta
	shape.set_shader_parameter("age", age)


# Bends a body along `track` between two distances from its start.
func lay(track: Curve3D, tail: float, front: float, thick: float):
	var spine := PackedVector3Array()
	for i in KNOTS:
		spine.append(track.sample_baked(lerpf(tail, front, float(i) / (KNOTS - 1))))
	# Carry the crown of the head back along the spine without twisting it.
	var up := Vector3(0, 1, 0.18)
	var ups := PackedVector3Array()
	ups.resize(KNOTS)
	for i in range(KNOTS - 1, -1, -1):
		var on := spine[maxi(i - 1, 0)].direction_to(spine[mini(i + 1, KNOTS - 1)])
		up = (up - on * up.dot(on)).normalized()
		ups[i] = up
	shape.set_shader_parameter("spine", spine)
	shape.set_shader_parameter("crown", ups)
	shape.set_shader_parameter("span", front - tail)
	shape.set_shader_parameter("girth", thick)


func pool(index: int, at: Vector3, radius: float):
	pools[index] = Vector4(at.x, -at.y, at.z, radius + 0.01)
	shape.set_shader_parameter("pools", pools)


# A smooth way through `points`, which are as on screen.
static func path(points: Array[Vector3]) -> Curve3D:
	var track := Curve3D.new()
	track.bake_interval = 10.0
	for i in points.size() - 1:
		for k in 8:
			track.add_point(flip(points[i].cubic_interpolate(points[i + 1], points[maxi(i - 1, 0)], points[mini(i + 2, points.size() - 1)], k / 8.0)))
	track.add_point(flip(points[-1]))
	return track


static func flip(p: Vector3) -> Vector3:
	return Vector3(p.x, -p.y, p.z)


# A crown of water at `at`, thrown towards `way`. `life` runs from 0 to 1.
func crown(index: int, at: Vector3, way: Vector3, size: float, life: float):
	var stance := Basis(Quaternion(Vector3.UP, way.normalized())).scaled(Vector3.ONE * size / 100.0)
	crowns[index] = Projection(Transform3D(stance, Vector3(at.x, -at.y, at.z)))
	lives[index] = life
	shape.set_shader_parameter("crowns", crowns)
	shape.set_shader_parameter("crown_life", lives)
