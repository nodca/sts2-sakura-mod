extends Node2D
# Water breaks over whoever was hit: a crown thrown at the viewer, then one thrown up. A
# whirlpool clenching around them (`upward`) throws only the second.

const Glass := preload("window.gd")
const LAST := 0.78

@export var upward := false
# How far below its anchor the thrown-up crown stands.
@export var rise := 60.0

var window := Glass.new()
# What it bends: the room as it now stands, with whoever was hit.
var room := BackBufferCopy.new()
# Echoes made of more water break wider.
@export var size := 1.0
var age := 0.0


func _ready():
	room.copy_mode = BackBufferCopy.COPY_MODE_VIEWPORT
	add_child(room)
	add_child(window)
	window.water.get_node("Dragon").hide()
	window.open(Rect2(-540, -540, 1080, 1000))
	paint()


func _process(delta: float):
	age += delta
	window.flow(delta)
	paint()


func paint():
	if age >= LAST:
		window.close()
		room.hide()
		return
	if upward:
		window.crown(1, Vector3(0, rise, 40), Vector3(0.05, 1.0, 0.45), 260.0 * size, (age + 0.03) / 0.60)
		return
	window.crown(0, Vector3(0, 0, 60), Vector3(-0.25, 0.5, 1.0), 225.0 * size, (age + 0.03) / 0.66)
	window.crown(1, Vector3(-10, 70, 0), Vector3(0.12, 1.0, 0.30), 200.0 * size, (age - 0.05) / 0.70)
