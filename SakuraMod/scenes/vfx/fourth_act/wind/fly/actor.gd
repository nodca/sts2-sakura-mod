extends "res://SakuraMod/scenes/vfx/fourth_act/common/rig.gd"

const STRIKES := [10, 20, 30]
const DIVE_HIT := 13
const LIFT := 10
const REST := {"Idle": "Grounded", "Hit": "GroundHit", "Death": "GroundDeath"}

var grounded := false
var next_hit := 0


func _ready():
	contacts["HighAttack"] = STRIKES[0]
	contacts["Dive"] = DIVE_HIT
	contacts["Takeoff"] = LIFT
	# The feet are 4.9 model units below centre, putting them on the stage floor.
	var model := preload("res://SakuraMod/scenes/vfx/fourth_act/wind/fly/Fly.glb").instantiate()
	mount(model, Vector2i(1024, 1024), 11.2, 234.0 / 4.9)


func begin(action: String, aim := Vector2.ZERO) -> bool:
	if action == "Hit" and (limit >= 0 or clip in ["Dive", "Takeoff"]):
		return false
	var animation: String = REST.get(action, action) if grounded else action
	if not super.begin(animation, aim):
		return false
	# The shared clock stops and hides both death variants under the Death cue.
	if action == "Death":
		clip = action
	next_hit = 0
	return true


func contact(index: int) -> bool:
	if index != next_hit or not super.contact(0):
		return false
	if clip == "HighAttack":
		next_hit += 1
		if next_hit < STRIKES.size():
			limit = STRIKES[next_hit] - 1
	elif clip == "Dive":
		grounded = true
	elif clip == "Takeoff":
		grounded = false
	return true


func finish():
	# Dive resolves even if the attack had no remaining target. Keep the
	# recovery playing through touchdown rather than restarting at Idle.
	if clip == "Dive" and limit >= 0:
		grounded = true
		limit = -1
	else:
		super.finish()


func windup_delta(delta: float) -> float:
	if clip in ["Dive", "Takeoff"]:
		return delta * (2.0 if fast_cast else 1.0)
	if clip == "HighAttack" and next_hit > 0 and limit >= 0:
		return delta * (3.0 if fast_cast else 1.8)
	return super.windup_delta(delta)


func pose(frame: float):
	super.pose(frame)
	body.position.x = 0.0
	if clip == "Dive":
		body.position.x = -112.0 * (smoothstep(6, DIVE_HIT, frame) - smoothstep(14, 27, frame))
	elif clip == "HighAttack":
		body.position.x = -64.0 * (smoothstep(6, 10, frame) - smoothstep(31, 46, frame))
