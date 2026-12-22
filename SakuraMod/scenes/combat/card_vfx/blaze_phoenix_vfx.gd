extends Node2D

const Motion = preload("res://SakuraMod/scenes/combat/card_vfx/blaze_motion.gd")
const FPS := 60.0
const IMPACT := 63

var caster_light: Sprite2D
var target_light: Sprite2D
var bird: Sprite2D
var kindle: Sprite2D
var cards: Array[Sprite2D] = []
var origin: Vector2
var target: Vector2
var unit: float
var facing: float
var strength: float
var impact_scale: float
var charge := false
var strike_at := INF
var ash_at := INF
var ash_anchor: Vector2


func floor_light(point: Vector2) -> Sprite2D:
	var ramp := Gradient.new()
	ramp.colors = PackedColorArray([Color(1,.75,.18,.79),Color(1,.34,.05,.3),Color(1,.2,.01,0)])
	ramp.offsets = PackedFloat32Array([0.,.38,1.])
	var radial := GradientTexture2D.new()
	radial.gradient = ramp
	radial.fill = GradientTexture2D.FILL_RADIAL
	radial.fill_from = Vector2(.5,.5)
	radial.fill_to = Vector2(1.,.5)
	var light := Sprite2D.new()
	light.texture = radial
	light.scale = Vector2(12,2.6)*unit
	light.modulate.a = 0.
	$Rear.add_child(light)
	light.global_position = point
	return light


func configure(view: Rect2, feet: Vector2, centre: Vector2, size: Vector2,
		count: int, empowered: bool, local_pile: bool) -> bool:
	bird = $Rear/Bird
	kindle = $Rear/Kindle
	unit = minf(view.size.x / 1920., view.size.y / 1080.)
	caster_light = floor_light(feet)
	target_light = floor_light(centre+Vector2(0,size.y*.5))
	facing = 1. if centre.x >= feet.x else -1.
	strength = clampf(count / 10., 0., 1.)
	charge = empowered
	bird.material.set_shader_parameter("charged", empowered)
	origin = feet
	origin.x = clampf(feet.x, view.position.x + 418.*unit, view.end.x - 418.*unit)
	origin.y = maxf(feet.y, view.position.y + 795.*unit)
	target = centre - Vector2(0, size.y * .03)
	impact_scale = minf(clampf(size.y / (340.*unit), .77, 1.17) * unit * (.965 + .105*strength),
		(target.y - view.position.y) / 573.)
	if local_pile:
		for i in mini(count, 6):
			var card: Sprite2D = $Fuel.duplicate()
			add_child(card)
			cards.append(card)
	return true


func impact(seconds: float) -> void:
	strike_at = seconds
	sample_at(seconds, Vector2.ZERO)


func ash(anchor: Vector2, seconds: float) -> void:
	ash_at = seconds
	ash_anchor = anchor


func plate(sprite: Sprite2D, data: Array, frame: int, anchor: Vector2, scale_xy: Vector2) -> void:
	sprite.visible = frame >= data[2] and frame <= data[3]
	if not sprite.visible:
		return
	sprite.hframes = data[0]
	sprite.vframes = data[1]
	sprite.frame = frame - int(data[2])
	sprite.scale = Vector2(data[4], data[5]) * scale_xy
	sprite.global_position = anchor + Vector2(data[6], data[7]) * scale_xy


func sample_at(seconds: float, pile: Vector2) -> void:
	var f := mini(62, roundi(seconds * FPS)) if is_inf(strike_at) else IMPACT + roundi((seconds-strike_at)*FPS)
	var axis := Vector2(facing,1.)
	caster_light.modulate.a = smoothstep(5.,12.,f)*(1.-smoothstep(48.,67.,f))
	target_light.modulate.a = smoothstep(61.,68.,f)*(1.-smoothstep(86.,110.,f))
	plate(kindle,Motion.KINDLE,f,origin,axis*unit)
	var front := f >= 58
	bird.visible = false
	$Dive.visible = false
	if f >= 12 and f <= 65:
		var chest: Vector2 = Motion.FLIGHT_PATH[f-12]
		var p := origin + (chest - Vector2(470,800))*axis*unit
		# Only warp the airborne path. Preserve the authored offset of beak from chest.
		var delta := target - origin - Vector2(970,-190)*axis*unit
		p += delta * smoothstep(47.,63.,f)
		plate($Dive if front else bird,Motion.FLIGHT,f,p,axis*unit*(.935+.13*strength)/.974)
	plate($Burst,Motion.BURST,f,target,axis*impact_scale)
	if not is_inf(ash_at):
		plate($Ash,Motion.ASH,64+roundi((seconds-ash_at)*FPS),ash_anchor,Vector2.ONE*unit)
	if f <= 34:
		for i in cards.size():
			var age := f-1.-i*(2.45 if cards.size()<=3 else 1.59)
			var t := clampf(age/23.,0.,1.)
			var end := origin + (Vector2(-98,-321)+Vector2.from_angle(i*2.4)*51.)*axis*unit
			var bend := pile - Vector2(signf(pile.x-end.x)*176.,718.+116.*cos(i*1.9))*unit
			var control := origin + Vector2(337,-767+116*i)*axis*unit
			var p := pile.bezier_interpolate(bend,control,end,t)
			var k := (1.-pow(1.-minf(1.,t*4.),3.))*(1.-smoothstep(.82,1.,t))
			var direction := (bend-pile)*(1.-t)*(1.-t) + 2.*(control-bend)*(1.-t)*t + (end-control)*t*t
			cards[i].rotation = wrapf(direction.angle()-PI,-PI,PI)*smoothstep(.32,.72,t)
			plate(cards[i],Motion.FUEL,roundi(age),p,Vector2.ONE*unit*k)
	else:
		for card in cards:
			card.visible = false
	queue_redraw()


func _draw() -> void:
	if charge and $Burst.visible and $Burst.frame >= 6 and $Burst.frame < 39:
		var t := float($Burst.frame)
		var alpha := smoothstep(6.,13.,t)*(1.-smoothstep(25.,39.,t))
		var pos := target - Vector2(0,130.*smoothstep(1.,18.,t)+64.*smoothstep(24.,43.,t))*impact_scale
		draw_set_transform(to_local(pos),0,Vector2(1,.88)*impact_scale)
		draw_arc(Vector2.ZERO,241.,0,TAU,96,Color(1,.91,.44,alpha),3.,true)
