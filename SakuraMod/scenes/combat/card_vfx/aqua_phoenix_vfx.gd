extends Node2D

# The session supplies absolute seconds. Sampling never starts a second clock or
# delays the attack; a late resolution can still start its own splash and ice.
const FPS := 60.0
const FEATHERS := 4
const FLIGHT := 20.0
const POOL := Vector2(244, 782)
const STRIKE := Vector2(1060, 660)
const CRYSTAL_OFFSETS := [Vector2(-40,-105),Vector2(-20,-135),Vector2(16,-144),Vector2(51,-108)]

var rear: Node2D
var bird: Sprite2D
var vortex: Sprite2D
var gold: Sprite2D
var wave: Sprite2D
var origin: Vector2
var facing: float
var unit: float
var airborne_shift: Vector2
var extra: bool
var closing := INF
var hits := []
var shards := []
var floor_y: float

func configure(viewport: Rect2, feet: Vector2, width: float, direction: float,
		centres: PackedVector2Array, sizes: PackedVector2Array, empowered: bool) -> bool:
	rear = $Rear
	bird = $Rear/Bird
	vortex = $Rear/Vortex
	gold = $Rear/SunThread
	wave = $Wave
	facing = direction
	extra = empowered
	unit = minf(viewport.size.x / 1920., viewport.size.y / 1080.)
	var rear_x := feet.x - facing * maxf(160. * unit, width * .94)
	origin = Vector2(clampf(rear_x, viewport.position.x + 160.*unit, viewport.end.x - 160.*unit), feet.y - 18.*unit)
	var scale_xy := Vector2(facing,1.) * unit
	airborne_shift = centres[0] - origin - (STRIKE - POOL) * scale_xy
	var lo := INF
	var hi := -INF
	floor_y = 0.
	for i in centres.size():
		var size := sizes[i]
		var foot := centres[i] + Vector2(0,size.y*.5)
		floor_y += foot.y
		lo = minf(lo, centres[i].x*facing)
		hi = maxf(hi, centres[i].x*facing)
		var hit := {"foot":foot, "size":clampf(size.y / (290.*unit),.77,1.24), "at":INF, "freeze":INF}
		if size != Vector2.ZERO:
			hit.splash = _copy($Splashes/SplashTemplate, foot, Vector2(0,-166), scale_xy*hit.size, 2.)
			hit.rime = _copy($Splashes/RimeTemplate, foot, Vector2(0,-139), scale_xy*hit.size, 1.25)
		hits.append(hit)
	floor_y /= centres.size()
	# Register the barrel against the enemy span rather than the camera. A lone
	# target still gets the full height and a lip that breaks just beyond it.
	var sx := clampf((hi-lo)/740.,.76*unit,1.28*unit)
	var sy := .92 * minf(unit, (floor_y-viewport.position.y)/760.)
	var mid := (lo+hi)*.5 - 110.*unit*(1.-smoothstep(0.,610.*unit,hi-lo))
	wave.global_position = Vector2(facing*(mid-110.*sx), floor_y-406.*sy)
	wave.scale = Vector2(facing*sx,sy)*2.25
	$Reflection.size = Vector2(1600,254)*unit
	$Reflection.global_position = Vector2(mid*facing-800.*unit, floor_y-12.*unit)
	vortex.global_position = origin
	gold.global_position = origin + Vector2(86,-170)*scale_xy
	gold.scale = 2.*scale_xy
	return true

func _copy(template: Sprite2D, foot: Vector2, offset: Vector2, factor: Vector2, atlas_scale: float) -> Sprite2D:
	var sprite := template.duplicate() as Sprite2D
	sprite.unique_name_in_owner = false
	sprite.material = template.material.duplicate()
	$Splashes.add_child(sprite)
	sprite.scale = factor * atlas_scale
	sprite.global_position = foot + offset * factor
	return sprite

func impact(index: int, seconds: float) -> void:
	hits[index].at = seconds*FPS
	if hits[index].has("splash"):
		_frame(hits[index].splash, 0.)

func release(survivors: PackedInt32Array, seconds: float) -> float:
	var order := 0
	for index in survivors:
		var hit: Dictionary = hits[index]
		if not hit.has("rime"): continue
		hit.freeze = maxf(65.,seconds*FPS) + order*3
		for k in FEATHERS:
			_add_feather(hit,k)
		order += 1
	# The pool stays open through the final staggered return. Missing nodes
	# never create ice or add a wait to gameplay.
	closing = maxf(78.,seconds*FPS)
	if order:
		closing = maxf(65.,seconds*FPS)+(order-1)*3+25.+(FEATHERS-1)*2+FLIGHT
	var end := closing+19.
	for hit in hits:
		if is_finite(hit.at): end = maxf(end,hit.at+20.)
	return end/FPS

func _add_feather(hit: Dictionary, k:int) -> void:
	var trail := Line2D.new()
	trail.gradient = Gradient.new()
	trail.gradient.colors = PackedColorArray([Color(.21,.75,1,0),Color(.77,1,1,.96)])
	trail.width = 6.*unit
	trail.visible = false
	$Ice.add_child(trail)
	var feather := Node2D.new()
	feather.visible = false
	$Ice.add_child(feather)
	var rim := [Vector2(-42,0),Vector2(-22,-11),Vector2(8,-15),Vector2(44,0),Vector2(7,10),Vector2(-17,7)]
	var colors := [Color("55c8ff"),Color("b7faff"),Color("fff9b9") if extra else Color.WHITE,
		Color("67dafa"),Color("3967ce"),Color("848dfb")]
	for i in rim.size():
		var facet := Polygon2D.new()
		facet.polygon = PackedVector2Array([rim[i],rim[(i+1)%rim.size()],Vector2(2,0)])
		facet.color = colors[i]
		feather.add_child(facet)
	var start: Vector2 = hit.foot + (CRYSTAL_OFFSETS[k]-Vector2(0,67))*Vector2(facing,1)*unit*hit.size
	shards.append({"node":feather,"trail":trail,"at":hit.freeze+25.+2*k,"start":start,
		"height":(184.+(3-k)*57.)*unit,"length":[72.,100.,112.,74.][k]/86.})

func _path(shard: Dictionary, u: float) -> Vector2:
	var t := u*u*(2.39-1.39*u)
	return (shard.start as Vector2).lerp(origin,t)-Vector2(facing*24.*unit,shard.height)*sin(t*PI)

func _fly(shard: Dictionary, f: float) -> void:
	var u: float = (f-shard.at)/FLIGHT
	var sprite: Node2D = shard.node
	var line: Line2D = shard.trail
	sprite.visible = u >= 0. and u < 1.
	line.visible = sprite.visible
	if not sprite.visible: return
	sprite.global_position = _path(shard,u)
	sprite.rotation = (_path(shard,u+.01)-sprite.global_position).angle()
	sprite.scale = Vector2(1,facing)*unit*shard.length*(1.-.51*u)*(1.-smoothstep(.85,1.,u))
	var points := PackedVector2Array()
	for i in 10:
		points.append(line.to_local(_path(shard,maxf(0.,u-(9-i)*.03))))
	line.points = points

func _frame(sprite: Sprite2D, frame: float) -> void:
	sprite.visible = frame >= 0. and frame < sprite.hframes*sprite.vframes
	if sprite.visible: sprite.frame = int(frame)

func sample_at(seconds: float) -> void:
	var f := seconds*FPS
	var flip := Vector2(facing,1.)*unit
	vortex.visible = f >= 6. and f < closing+13.
	vortex.frame = int(f)%20
	var radius := 1.5 - .5 * smoothstep(17., 29., f)
	if is_finite(closing):
		radius += .57 * smoothstep(closing-15., closing, f)
		radius *= 1. - smoothstep(closing, closing+13., f)
	vortex.scale = flip * 2. * smoothstep(6., 13., f) * radius
	_frame(bird,f-1.)
	if bird.visible:
		var px := 504.+maxf(0.,floorf(f)-25.)*25.
		# Keep the rising tail on the pool, then scale about the breast and
		# finally the strike point so the beak still lands on the damage cue.
		var growth := .15 * smoothstep(9., 16., f) + .15 * smoothstep(16., 24., f)
		growth -= .05 * smoothstep(28., 38., f)
		var pivot := POOL.lerp(Vector2(428, 292), smoothstep(16., 25., f))
		pivot = pivot.lerp(STRIKE, smoothstep(30., 42., f))
		var centre := Vector2(px, 440)
		var offset := centre - POOL + (centre - pivot) * growth
		bird.global_position = origin + offset * flip + airborne_shift * smoothstep(20., 42., f)
		bird.scale = flip * 2. * (1. + growth)
		# The launch spray shares the bird atlas but belongs on the floor.
		var drift := (POOL - pivot) * growth / (1. + growth)
		var pin := drift * (1. - smoothstep(29., 36., f)) / Vector2(1008, 896)
		bird.material.set_shader_parameter("tail_pin", pin)
	if extra and not shards.is_empty(): _frame(gold,f-closing+14.)
	_frame(wave,f-40.)
	if wave.visible: wave.material.set_shader_parameter("beat",f)
	for i in hits.size():
		var hit: Dictionary = hits[i]
		if not hit.has("splash"): continue
		_frame(hit.splash,f-hit.at)
		_frame(hit.rime,f-hit.freeze)
		if hit.rime.visible: hit.rime.material.set_shader_parameter("beat",f-hit.freeze)
	for shard in shards: _fly(shard,f)
	$Reflection.visible = f>62. and f<86.
	$WetFrame.visible = $Reflection.visible
	if $Reflection.visible: $Reflection.material.set_shader_parameter("beat",f)
