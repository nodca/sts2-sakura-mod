@tool
extends Node2D

# The path is baked in rig coordinates, so it also works on pause and reverse seek.
@export var path:PackedVector2Array
@export var phase:float=-1.0:
	set(value):
		phase=value
		queue_redraw()

func point(t:float) -> Vector2:
	var i:=clampi(floori(t),0,path.size()-2)
	return path[i].lerp(path[i+1],clampf(t-i,0,1))

func _draw() -> void:
	if phase<=0 or phase>=59 or path.is_empty():return
	var finish:=float(path.size()-1)
	var head:=minf(phase,finish)
	var tail:=maxf(phase-23.0,0.0)
	if tail>=head:return
	var fade:=smoothstep(0.0,5.0,phase)*(1.0-smoothstep(finish,finish+23.0,phase))
	var offsets:=[-9.0,0.0,14.0]
	for band in 3:
		var points:=PackedVector2Array()
		var colors:=PackedColorArray()
		for i in 21:
			var s:=i*.05
			var at:=lerpf(tail,head,s)
			var norm:=(point(at+.55)-point(at-.55)).normalized().orthogonal()
			points.append(point(at)+norm*offsets[band]*(1.35-s))
			colors.append(Color([Color("99e3ff"),Color("e9fbff"),Color("ffeab9")][band],fade*(.26+.74*s)*[.32,.96,.81][band]))
		draw_polyline_colors(points,colors,[24.0,5.6,2.2][band],true)
	for i in range(2,path.size(),3):
		if i>=head:break
		var alpha:=fade*(1.0-smoothstep(0.0,16.0,phase-i))
		if alpha<=0:continue
		var p:=path[i]+Vector2(sin(4.3*i),cos(.8*i))*(21.0+phase-i)
		var size:=5+alpha*7
		var color:=Color(Color("fff4dd"),alpha)
		draw_line(p-Vector2.UP*size,p+Vector2.UP*size,color,2.0,true)
		draw_line(p-Vector2.RIGHT*size*.68,p+Vector2.RIGHT*size*.68,color,2.0,true)
