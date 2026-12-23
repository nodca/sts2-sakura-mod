extends Node2D
# Where one of Fly's thrown feathers cuts its target.

const Brush := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/brush.gd")
# Direction of every cut, in radians; two cross.
@export var angles := PackedFloat32Array([2.5])
@export var reach := 210.0

var brush := Brush.new()
var age := 0.0


func _ready():
	add_child(brush)
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	brush.wipe(age)
	for i in angles.size():
		var t := age - i * 0.05
		if t < 0.0:
			continue
		var along := Vector2.from_angle(angles[i])
		var across := along.orthogonal() * (1.0 if along.y > 0.0 else -1.0)
		var path := Brush.curve(-along * reach, across * reach * 0.55, along * reach * 1.25)
		var head := 1.0 - pow(1.0 - clampf(t / 0.1, 0.0, 1.0), 2.0)
		var tail := pow(clampf((t - 0.05) / 0.26, 0.0, 1.0), 1.5)
		brush.stroke(path, tail, head, reach * 0.105, 1.0, 0.6, 0.4, 0.42, signf(across.cross(along)))
		# The air it splits: slivers thrown on past the target.
		for j in 5:
			var out := Vector2.from_angle(angles[i] + (j - 2) * 0.3)
			var run := 1.0 - pow(1.0 - clampf((t - 0.03) / 0.3, 0.0, 1.0), 3.0)
			var far := reach * (0.95 + 0.24 * ((j * 2) % 3))
			var sliver := Brush.curve(out * reach * 0.15, out * far * 0.6 + across * 12, out * far)
			brush.stroke(sliver, run * 1.2 - 0.32, run, 4.6 - (j % 2) * 1.6, 1.0 - smoothstep(0.16, 0.34, t), 0.7, 0.3)
		for j in 3:
			var life := (t - 0.04) / 0.62
			if life <= 0.0 or life >= 1.0:
				continue
			var go := Vector2.from_angle(angles[i] + (j - 1) * 0.55)
			var at := go * reach * (0.2 + 0.95 * (1.0 - pow(1.0 - life, 2.6))) + Vector2(0, 95 * life * life)
			brush.feather(at, angles[i] + j * 2.1 + life * (4.0 - j), 0.34, 1.0 - smoothstep(0.55, 1.0, life), cos(life * 7.0 + j))
	brush.done()
