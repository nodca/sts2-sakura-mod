extends "void.gd"
# 无 takes hold: the drained circle her rig has closed round the target tightens, tears and
# sinks into them, and their colour comes back. Everyone who receives the power gets one.

var age := 0.0


func _ready():
	paint()


func _process(delta: float):
	age += delta
	paint()


func paint():
	wipe(age)
	var shut := smoothstep(0.06, 0.52, age)
	var press_in := sin(clampf(age / 0.12, 0.0, 1.0) * PI) * 12.0
	draw_in(CHEST, age / 0.5, 26.0, SEAL * 1.7, 13, 5.5, 1.1)
	drain(CHEST, (SEAL - press_in) * (1.0 - shut), 1.0, maxf(exp(-age * 8.0), shut), 4.0 * shut * (1.0 - shut) * 0.8)
	# What is left of it stays in her a moment as a drop of dark.
	var drop := smoothstep(0.34, 0.48, age)
	ball(CHEST, 17.0 * drop, Vector2.LEFT, 0.0, clampf((age - 0.56) / 0.26, 0.0, 1.0), 0.8)
	done()
