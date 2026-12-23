extends "void.gd"
# 削弱 takes hold: the strip of her wall, already wound loosely round the target by her rig,
# pulls tight, wrings the strength out of them and comes apart. Everyone weakened gets one.

var age := 0.0


func _ready():
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	wipe(age)
	# Two pulls, the second harder.
	var grip := 0.62 * (1.0 - pow(1.0 - clampf(age / 0.14, 0.0, 1.0), 3.0)) \
		+ 0.38 * (1.0 - pow(1.0 - clampf((age - 0.27) / 0.12, 0.0, 1.0), 3.0))
	var gone := smoothstep(0.52, 0.95, age)
	wind(grip, 1.0 - smoothstep(0.75, 0.98, age), gone)
	for pull: float in [0.1, 0.37]:
		var t := (age - pull) / 0.2
		if t <= 0.0 or t >= 1.0:
			continue
		# Squeezed out to both sides where the loops bite.
		for i in 6:
			var side := -1.0 if i % 2 else 1.0
			var from := CHEST + Vector2(side * (COIL_TIGHT.x + 4.0), -48.0 + 44.0 * floorf(i / 2.0))
			var out := Vector2(side, -0.28 + 0.24 * floorf(i / 2.0)) * (74.0 if pull > 0.2 else 50.0)
			brush.stroke(PackedVector2Array([from, from + out]), t * t, minf(t * 2.4, 1.0), 5.0)
	# What it wrung out of them blows away off their shoulders, back towards her.
	for i in 6:
		var t := (age - 0.40 - 0.03 * fposmod(i * 2.0, 5.0)) / 0.46
		if t <= 0.0 or t >= 1.0:
			continue
		var from := CHEST + Vector2(-46.0 + 22.0 * i, -34.0 - 9.0 * fposmod(i * 2.0, 3.0))
		var to := from + Vector2(150.0 + 16.0 * i, -46.0 - 22.0 * fposmod(i * 2.0, 5.0))
		brush.stroke(Brush.curve(from, from + Vector2(30.0, -74.0), to), t * t, 1.0 - pow(1.0 - t, 2.0), 6.0, 0.9, 0.7, 0.6)
	done()
