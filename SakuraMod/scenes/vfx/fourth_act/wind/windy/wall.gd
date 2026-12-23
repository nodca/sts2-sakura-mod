extends "res://SakuraMod/scenes/vfx/fourth_act/wind/windy/gale.gd"
# The wind wall: one ring of wind round Windy for every attack it will still turn away.

const RINGS := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/windy/hit.gd").RINGS

@export var layers := 3
var age := 0.0
var shown: Array[float] = [0.0, 0.0, 0.0, 0.0, 0.0]


func _process(delta: float):
	age += delta
	wipe(age)
	for i in RINGS.size():
		# A lost ring is gone at once: its own scene breaks it.
		shown[i] = minf(shown[i] + delta * 3.0, 1.0) if i < layers else 0.0
		if shown[i] <= 0.0:
			continue
		for arc in 2:
			var path := PackedVector2Array()
			var depth := PackedFloat32Array()
			for k in 33:
				var a: float = arc * PI + i * 1.3 + age * (2.5 + 0.25 * i) + k / 32.0 * 2.7
				var r := (168.0 - 8.0 * (i % 3)) * lerpf(1.6, 1.0, shown[i])
				path.append(Vector2(cos(a) * r - 10.0, RINGS[i] + sin(a) * r * 0.2 + cos(a) * (9.0 if i % 2 else -9.0)))
				depth.append(sin(a))
			front.stroke(path, 0.0, shown[i], 12.0, 1.0, 0.62, 0.55, 0.0, 1.0, depth, 1.0)
	done()
