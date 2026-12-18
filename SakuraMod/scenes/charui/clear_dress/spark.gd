extends Node2D

const ICE := Color("acf2ff")
const GOLD := Color("ffdd93")
const PEARL := Color("fffcf5")

var ms := -1.
var tip := Vector2.ZERO
var shaft_angle := 0.

func sample(time: float, staff: Node2D) -> void:
	ms = time
	self_modulate.a = 1. if ms >= 145 and ms < 848 else 0.
	if self_modulate.a > 0:
		tip = staff.transform * Vector2(0,-499.056) - position
		shaft_angle = staff.rotation
		queue_redraw()

func _star(p: Vector2, size: float, color: Color, tilt: float = 0.) -> void:
	if size <= 0. or color.a <= 0.:
		return
	var points := PackedVector2Array()
	for i in 8:
		points.append(p+Vector2.from_angle(i*PI/4+tilt)*size*(.21 if i%2 else 1.))
	draw_colored_polygon(points,color)

func _halo(p: Vector2, size: float, color: Color) -> void:
	for i in range(16,0,-1):
		draw_circle(p,size*i/16.,Color(color,color.a*.15*(1.-i/17.)),true,-1,true)

func _draw() -> void:
	if ms < 145. or ms >= 848.:
		return
	var charge := smoothstep(145.,268.,ms)*(1.-smoothstep(405.,500.,ms))
	if charge > 0.:
		var head := tip + Vector2(0,96.5).rotated(shaft_angle)
		_halo(tip,65,Color(ICE,.65*charge))
		_halo(head,107,Color(ICE,.32*charge))
		_star(tip,28*charge,Color(PEARL,charge),ms*.004)
		_star(head,17*charge,Color(PEARL,charge),shaft_angle)
		for i in 8:
			var u := (ms-108-15*i)/148.
			if u <= 0. or u >= 1.: continue
			var p := head+Vector2.from_angle(3.88*i+.84*u)*(124-78*u)
			_star(p,12*sin(PI*u),ICE if i%3 else GOLD,.4*u)
	if ms < 460.:
		return
	var power := smoothstep(460.,553.,ms)
	var fade := 1.-smoothstep(495.,696.,ms)
	var radius := 36.+176.*power+58.*smoothstep(553.,717.,ms)
	if fade > 0.:
		var rings := smoothstep(460.,493.,ms)*fade
		draw_arc(Vector2.ZERO,radius,0,TAU,120,Color(ICE,.8*rings),2.7,true)
		draw_arc(Vector2.ZERO,radius*.93,0,TAU,120,Color(GOLD,.64*rings),1.55,true)
		_halo(Vector2.ZERO,247,Color(Color("71dcff"),.69*rings))
		_halo(Vector2.ZERO,115,Color(ICE,.93*rings))
		_halo(Vector2.ZERO,65,Color(PEARL,.93*fade))
		var pulse := sin(PI*minf(1.,(ms-460.)/164.))
		_star(Vector2.ZERO,34+71*pulse,Color(PEARL,fade),.24+.42*power)
		_star(Vector2.ZERO,22+43*pulse,Color(PEARL,.88*fade),1.025+.42*power)
		for i in 8:
			var a := PI*i/4+.3*power
			_star(Vector2.from_angle(a)*radius,(8 if i%2 else 15)*fade,Color(GOLD if i%2 else PEARL,rings),a)
	for i in 28:
		var life := (ms-460-((i*17)%103))/(167.+(i*13)%95)
		if life <= 0. or life >= 1.: continue
		var radius_at_age := 47.+(i%5)*8+(1.-pow(1.-life,2.35))*(113+93*(.5+.5*sin(i*17.3)))
		var p := Vector2.from_angle(i*2.39996+.14)*radius_at_age+Vector2(18,-46)*life
		_star(p,(9 if i%3 else 17)*sin(PI*life),Color(GOLD if i%4==1 else PEARL,sin(PI*life)),.72*life)
