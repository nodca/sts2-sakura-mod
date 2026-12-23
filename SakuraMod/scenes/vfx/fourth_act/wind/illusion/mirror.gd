extends Node2D
# The gold-framed mirror Illusion stands in front of a target. Whole, it turns edge to face once
# the reflections have reached it; broken, it bursts from its first frame. Both scenes
# share this script, so the one that breaks looks exactly like the one that stood there.

const GLASS := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/glass.gdshader")
const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
const SILK := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/illusion/silk.gdshader")
const HALF := Vector2(132, 266)
const STRUCK := Vector2(14, -40)
const LIGHT: Dictionary[StringName, Color] = {&"violet": Color(1.0, 0.95, 0.82), &"plum": Color(1.0, 0.80, 0.40)}
const SPOKES := 13
const OPENS := 0.30
const CRACK := 0.05

@export var broken := false
# 2 on Fast Mode, like the rig.
var speed := 1.0
var age := 0.0
var shards: Array[PackedVector2Array] = []
var glass := ShaderMaterial.new()
var pane := Node2D.new()
var brush := Brush.new()
var light := Brush.new()


func _ready():
	glass.shader = GLASS
	pane.material = glass
	pane.draw.connect(draw_pane)
	# The screen is copied once a frame unless asked: take it with the target already drawn.
	var copy := BackBufferCopy.new()
	copy.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(copy)
	add_child(pane)
	brush.ink = SILK
	light.ink = SILK
	light.tint = LIGHT
	add_child(brush)
	add_child(light)
	cut()
	paint()


# Triangles about the struck point, then the pieces between them and the frame.
func cut():
	var inner := PackedVector2Array()
	var outer := PackedVector2Array()
	for i in SPOKES:
		var angle := (i + 0.34 * sin(i * 5.1)) * TAU / SPOKES
		var way := Vector2.from_angle(angle)
		var reach := INF
		for axis in 2:
			if absf(way[axis]) > 0.001:
				reach = minf(reach, (signf(way[axis]) * HALF[axis] - STRUCK[axis]) / way[axis])
		outer.append(STRUCK + way * reach)
		inner.append(STRUCK + way * minf(reach * 0.62, 72.0 + 44.0 * absf(sin(i * 2.7))))
	for i in SPOKES:
		var n := (i + 1) % SPOKES
		shards.append(PackedVector2Array([STRUCK, inner[i], inner[n]]))
		var rim := PackedVector2Array([inner[i], outer[i]])
		# Keep the corner of the frame that lies between two spokes.
		for corner in [Vector2(1, 1), Vector2(-1, 1), Vector2(-1, -1), Vector2(1, -1)]:
			var at: Vector2 = corner * HALF
			var turn := (outer[i] - STRUCK).angle_to(at - STRUCK)
			if turn > 0.0 and turn < (outer[i] - STRUCK).angle_to(outer[n] - STRUCK):
				rim.append(at)
		rim.append(outer[n])
		rim.append(inner[n])
		shards.append(rim)


func _process(delta: float):
	age += delta * speed
	paint()


func paint():
	glass.set_shader_parameter("turn", 0.9 if broken else 0.9 - 1.6 * pow(1.0 - clampf((age - OPENS) / 0.3, 0.0, 1.0), 2.0))
	glass.set_shader_parameter("flash", clampf(1.0 - age / 0.07, 0.0, 1.0) * 0.85 if broken else clampf(1.0 - absf(age - OPENS - 0.03) / 0.06, 0.0, 1.0) * 0.6)
	pane.queue_redraw()
	brush.wipe(age)
	light.wipe(age)
	if broken:
		burst()
	brush.done()
	light.done()


func draw_pane():
	if not broken:
		var t := clampf((age - OPENS) / 0.13, 0.0, 1.0)
		if t <= 0.0:
			return
		var open := sin(t * PI * 0.5) + 0.10 * sin(t * PI)
		var whole := PackedVector2Array([-HALF, Vector2(HALF.x, -HALF.y), HALF, Vector2(-HALF.x, HALF.y)])
		pane.draw_polygon(Transform2D(0.0, Vector2(open, 1.0), 0.0, Vector2.ZERO) * whole, [Color.WHITE], whole)
		return
	for i in shards.size():
		var shard := shards[i]
		var centre := Vector2.ZERO
		for point in shard:
			centre += point / shard.size()
		var rim := i % 2 == 1
		var t := maxf(0.0, age - CRACK - (0.035 if rim else 0.0))
		var life := t / (0.64 + 0.05 * (i % 5))
		if life >= 1.0:
			continue
		var out := (centre - STRUCK).normalized()
		# Nothing hangs over the target's head: what flies up also flies wide.
		if out.y < -0.5:
			out = Vector2(signf(out.x) * maxf(absf(out.x), 0.62), out.y * 0.7)
		var fling := (230.0 if rim else 330.0) + 80.0 * sin(i * 3.7)
		var at := centre + out * (2.5 + fling * (1.0 - exp(-t * 7.5))) + Vector2(-70, 760 * t) * t
		var spin := sin(i * 4.3) * 5.0 * t
		var flip := cos(t * (4.0 + 3.0 * absf(sin(i * 1.9))))
		var size := 1.0 - pow(life, 4.0)
		var place := Transform2D(spin, Vector2(size * signf(flip + 0.001) * maxf(absf(flip), 0.3), size), 0.0, at) * Transform2D(0.0, -centre)
		# The back of a shard is dark.
		pane.draw_polygon(place * shard, [Color.WHITE if flip > 0.0 else Color(0.50, 0.34, 0.78)], shard)


# The blow itself: needles of light out of the struck point, and torn gauze.
func burst():
	var t := age / 0.24
	for i in 9:
		var way := Vector2.from_angle(i * TAU / 9.0 + 0.4 * sin(i * 2.3))
		var far := 300.0 + 130.0 * absf(sin(i * 3.1))
		light.stroke(Brush.curve(STRUCK + way * 20, STRUCK + way * far * 0.5, STRUCK + way * far),
			clampf(t * 1.5 - 0.5, 0.0, 1.0), 1.0 - pow(1.0 - clampf(t * 1.6, 0.0, 1.0), 3.0), 9.0, 1.0, 0.3, 0.2)
	for i in 5:
		var way := Vector2.from_angle(PI + (i - 2) * 0.62)
		var life := clampf((age - 0.04) / (0.5 + 0.04 * i), 0.0, 1.0)
		var from := STRUCK + way * 40
		var to := STRUCK + way * (250 + 40 * (i % 2)) + Vector2(0, 70)
		brush.stroke(Brush.curve(from, from.lerp(to, 0.5) + way.orthogonal() * (70 if i % 2 else -70), to),
			pow(life, 1.4), 1.0 - pow(1.0 - life, 2.6), 9.0, 1.0, 0.6, 0.6)
