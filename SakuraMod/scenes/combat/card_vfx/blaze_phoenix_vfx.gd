extends Node2D

# Everything is placed in the 1920 x 1080 layout the flames were composed in:
# the caster's feet at FEET, the target's heart at HIT. Colours are premultiplied,
# so one layer can hold both opaque ink and light that adds to the stage.
const Motion = preload("res://SakuraMod/scenes/combat/card_vfx/blaze_motion.gd")
const FPS := 60.0
const IMPACT := 63
const HOLD := 3
const FEET := Vector2(470,800)
const HIT := Vector2(1440,610)
const WAND := Vector2(548,439)
const BEAK := Vector2(138,52)
const COIL := 47.0
const COILED := Vector2(408,350)
const DIVE_ANGLE := .56
const GOLD := Color("ffbb24")
const LIGHT := Color("fff398")
const HOT := Color("ffffe1")
const ORANGE := Color("ff6210")
const ASH := Color("622535")
# Angle, length and delay of the tongues torn out behind the target.
const LANCES := [Vector3(-.78,.62,2.), Vector3(-.4,.9,.8), Vector3(-.08,.68,2.4),
	Vector3(.2,1.12,0.), Vector3(.47,.84,1.2), Vector3(.74,.55,2.6)]
# How much of a glow is added light. The rest covers, so it still tints a pale sky.
const ADDITIVE := .66

@export var bird_atlas: Texture2D
@export var wings_atlas: Texture2D
@export var curls_atlas: Texture2D
@export var halo: Texture2D

# Rear moves to the room's back container, so its layers are held, not looked up.
@onready var rear_light: Node2D = $Rear/Light
@onready var rear_fire: Node2D = $Rear/Fire
@onready var rear_spark: Node2D = $Rear/Spark

var frame := 0
var struck := -1
var ash_frame := -1
var cards := 0
var pile: Vector2
var ash_anchor: Vector2
var strike_at := INF
var ash_at := INF
var unit: float
var strength: float
var charge := false
var fuel: int
var caster: Transform2D
var victim: Transform2D
var dive: PackedVector2Array
var trail: Array[Dictionary] = []
var embers: Array[Dictionary] = []


func configure(view: Rect2, feet: Vector2, centre: Vector2, size: Vector2,
		count: int, empowered: bool, local_pile: bool) -> bool:
	unit = minf(view.size.x / 1920., view.size.y / 1080.)
	strength = clampf(count / 10., 0., 1.)
	charge = empowered
	fuel = mini(count, 6)
	cards = fuel if local_pile else 0
	$Fire.material.set_shader_parameter("charged", empowered)
	rear_fire.material = $Fire.material
	var facing := 1. if centre.x >= feet.x else -1.
	var origin := feet
	origin.x = clampf(feet.x, view.position.x + 418.*unit, view.end.x - 418.*unit)
	origin.y = maxf(feet.y, view.position.y + 795.*unit)
	var target := centre - Vector2(0, size.y * .03)
	var impact_scale := minf(clampf(size.y / (340.*unit), .77, 1.17) * unit * (.965 + .105*strength),
		(target.y - view.position.y) / 573.)
	caster = Transform2D(0., Vector2(facing,1.)*unit, 0., origin)*Transform2D(0., -FEET)
	victim = Transform2D(0., Vector2(facing,1.)*impact_scale, 0., target)*Transform2D(0., -HIT)
	# Coil back behind the caster, hang, then fall through the target in one accelerating arc.
	var start := COILED
	var end := caster.affine_inverse() * target - BEAK * wingspan(IMPACT)
	var reach := start.distance_to(end)
	dive = [start, start + Vector2(.3*reach,-.13*reach), end - Vector2.from_angle(DIVE_ANGLE)*reach*.36, end]
	scatter()
	rear_light.draw.connect(draw_rear_light)
	rear_fire.draw.connect(draw_rear_fire)
	rear_spark.draw.connect(draw_rear_spark)
	$Light.draw.connect(draw_light)
	$Fire.draw.connect(draw_fire)
	$Spark.draw.connect(draw_spark)
	$Cards.draw.connect(draw_cards)
	return true


func impact(seconds: float) -> void:
	strike_at = seconds
	sample_at(seconds, pile)


func ash(anchor: Vector2, seconds: float) -> void:
	ash_at = seconds
	ash_anchor = anchor


func sample_at(seconds: float, pile_anchor: Vector2) -> void:
	pile = pile_anchor
	struck = -1 if is_inf(strike_at) else roundi((seconds-strike_at)*FPS)
	# The contact pose holds for a beat; only the flash moves through it.
	frame = mini(IMPACT-1, roundi(seconds*FPS)) if struck < 0 else IMPACT + maxi(0,struck-HOLD)
	ash_frame = -1 if is_inf(ash_at) else roundi((seconds-ash_at)*FPS)
	for layer: Node2D in [rear_light, rear_fire, rear_spark, $Light, $Fire, $Spark, $Cards]:
		layer.queue_redraw()


# --- Motion ------------------------------------------------------------------

func chest(f: float) -> Vector2:
	if f <= 38.:
		var at := clampf(f-11., 0., 27.)
		return Motion.RISE[int(at)].lerp(Motion.RISE[mini(27,int(at)+1)], fposmod(at,1.))
	if f <= COIL:
		return Motion.RISE[27].lerp(COILED, smoothstep(38.,COIL,f))
	var t := pow(minf(1.,(f-COIL)/(IMPACT-COIL)), 2.1)
	return dive[0].bezier_interpolate(dive[1], dive[2], dive[3], t)


func wingspan(f: float) -> float:
	return (.74+.26*smoothstep(12.,28.,f))*(.856+.144*smoothstep(48.,59.,f))*(.935+.13*strength)


func scatter() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 220
	for i in 142:
		trail.append({birth=rng.randf_range(14.,62.), life=rng.randf_range(11.,25.),
			ring=Vector2.from_angle(rng.randf()*TAU), size=rng.randf_range(.24,1.)})
	rng.seed = 900
	for i in 234:
		var side := 1. if i % 2 else -1.
		var blast := i < 80
		var birth := rng.randf_range(63.,68.) if blast else rng.randf_range(79.,100.)
		var v := 1.-smoothstep(78.,105.,birth)
		var from := HIT if blast else HIT + Vector2(side*rng.randf_range(178.,379.)*v,
			-(1.-v)*117.-rng.randf_range(-40.,291.)*v)
		# The blast carries on through the target; later embers rise off the wings.
		var drift := Vector2(rng.randf_range(-170.,470.),rng.randf_range(-330.,170.)) if blast \
			else Vector2(side*rng.randf_range(-54.,112.),rng.randf_range(-228.,20.))
		embers.append({birth=birth, life=rng.randf_range(13.,26.), from=from, drift=drift,
			phi=rng.randf()*TAU, side=side, curl=not blast and i % 5 == 0})


# --- Ink ---------------------------------------------------------------------

func ink(color: Color, alpha: float, additive := 0.) -> Color:
	return Color(color.r*alpha, color.g*alpha, color.b*alpha, alpha*(1.-additive))


func glow(on: CanvasItem, space: Transform2D, p: Vector2, r: float, color: Color, alpha: float, squash := 1.) -> void:
	if alpha <= .004 or r < 1.:
		return
	on.draw_set_transform_matrix(space)
	var half := Vector2(r,r*squash)
	on.draw_texture_rect(halo, Rect2(p-half,2.*half), false, ink(color,minf(alpha,1.),ADDITIVE))


func stamp(on: CanvasItem, atlas: Texture2D, cell: Array, space: Transform2D, p: Vector2,
		angle: float, size: Vector2, color := Color.WHITE) -> void:
	if minf(absf(size.x),absf(size.y)) < .004:
		return
	on.draw_set_transform_matrix(space*Transform2D(angle,size,0.,p))
	on.draw_texture_rect_region(atlas, Rect2(cell[2],cell[1].size), cell[1], color)


func held(clip: Array, f: int) -> Array:
	var cell: Array = clip[0]
	for entry: Array in clip:
		if entry[0] > f:
			break
		cell = entry
	return cell


func curl(on: CanvasItem, space: Transform2D, p: Vector2, angle: float, span: float, age: float, alpha := 1.) -> void:
	if span >= 2.:
		stamp(on, curls_atlas, Motion.CURL[int(clampf(age,0.,1.)*19.)], space, p, angle,
			Vector2.ONE*span/173., ink(Color.WHITE,alpha))


func star(on: CanvasItem, space: Transform2D, p: Vector2, r: float, color := HOT, alpha := 1.,
		angle := 0., ratio := 1.4) -> void:
	if r < .5:
		return
	var cell := 0 if r < 16. else 1 if r < 90. else 2
	stamp(on, curls_atlas, Motion.STAR[cell], space, p, angle,
		Vector2(r,r*ratio)/[12.,56.,240.][cell], ink(color,alpha))


func seed_at(on: CanvasItem, space: Transform2D, p: Vector2, angle: float, r: float, color: Color, alpha := 1.) -> void:
	if r >= .5:
		stamp(on, curls_atlas, Motion.SEED[0], space, p, angle, Vector2.ONE*r/32., ink(color,alpha))


# --- Behind the creatures ----------------------------------------------------

func draw_rear_light() -> void:
	var on: CanvasItem = rear_light
	var f := float(frame)
	var warm := smoothstep(5.,12.,f)*(1.-smoothstep(48.,67.,f))
	glow(on, caster, FEET, 445., ORANGE, .6*warm, .24)
	glow(on, caster, FEET, 279., GOLD, .6*warm, .09)
	if struck >= 0:
		var ground := HIT + Vector2(0,190)
		var blaze := 1.-smoothstep(91.,110.,f)
		glow(on, victim, ground, 445., ORANGE, .8*blaze, .24)
		glow(on, victim, ground, 279., GOLD, .75*blaze, .09)
		var burst := 1.-smoothstep(0.,16.,float(struck))
		glow(on, victim, ground, 700., GOLD, .7*burst, .2)
	var gather := smoothstep(5.,17.,f)*(1.-smoothstep(22.,36.,f))
	glow(on, caster, chest(f)+Vector2(0,58), 287., ORANGE, gather*.6)
	if frame < 58:
		bird_light(on)


func draw_rear_fire() -> void:
	var on: CanvasItem = rear_fire
	var f := float(frame)
	var n := 6+fuel
	var power := smoothstep(5.,17.,f)*(1.-smoothstep(22.,36.,f))
	if power > 0.:
		for i in n:
			var a := f*.228+TAU*i/n
			var r := (159.+42.*sin(i*4.24))*(1.-.42*smoothstep(17.,34.,f))
			curl(on, caster, chest(f)+Vector2(0,58)+Vector2(cos(a),.77*sin(a))*r, a+1.49,
				(95.+42.*cos(i*4.3))*power, (f+i%5)/41.)
	if frame < 58:
		bird(on)
	if struck >= 0:
		lances(on)


# The dive's fire tears out behind the target before the wings gather it up.
func lances(on: CanvasItem) -> void:
	for i in LANCES.size():
		var lance: Vector3 = LANCES[i]
		var t := (struck-lance.z)/(8.+i%3)
		if t <= 0. or t >= 1.:
			continue
		var along := 1.-pow(1.-t,3.)
		var length := lance.y*smoothstep(0.,.22,t)*(1.-.4*smoothstep(.5,1.,t))
		# Burn thin rather than fade, so the tongue stays ink to its last frame.
		stamp(on, curls_atlas, Motion.LANCE[int(fposmod(t*13.+i*7.,20.))], victim,
			HIT+Vector2.from_angle(lance.x)*(30.+250.*along*lance.y), lance.x,
			Vector2(length,length*.8*(1.-smoothstep(.15,1.,t))))


func draw_rear_spark() -> void:
	var on: CanvasItem = rear_spark
	var f := float(frame)
	var k := smoothstep(1.,7.,f)*(1.-smoothstep(12.,24.,f))
	glow(on, caster, WAND, 131., GOLD, k*.84)
	star(on, caster, WAND, 46.*k, HOT, 1., f*.068)
	var ripple := 109.*(1.-pow(1.-clampf(f/21.,0.,1.),3.))/239.
	stamp(on, curls_atlas, Motion.RING[0], caster, WAND, 0., Vector2.ONE*ripple, ink(LIGHT,k*.75))
	if frame < 58:
		crown_light(on)
	sparks(on)


func sparks(on: CanvasItem) -> void:
	for i in trail.size():
		var s := trail[i]
		var t: float = (frame-s.birth)/s.life
		if t <= 0. or t >= 1.:
			continue
		var p: Vector2 = chest(s.birth)+s.ring*(77.+190.*smoothstep(20.,36.,s.birth))*s.size-t*Vector2(85,140)
		var k: float = sin(t*PI)*s.size
		glow(on, caster, p, k*26., ORANGE, .42*k)
		if i % 10 == 0:
			star(on, caster, p, k*12., LIGHT)
		else:
			seed_at(on, caster, p, -2.12+t*.62, 12.*k, [LIGHT,ORANGE,GOLD][i%3])


# --- The bird ----------------------------------------------------------------

func bird_alpha() -> float:
	return 1. if struck <= HOLD else [.62,.24][struck-HOLD-1] if struck <= HOLD+2 else 0.


func bird(on: CanvasItem) -> void:
	var alpha := bird_alpha()
	if frame >= 12 and alpha > 0.:
		stamp(on, bird_atlas, held(Motion.BIRD,mini(frame,IMPACT)), caster, chest(frame), 0.,
			Vector2.ONE*wingspan(frame), ink(Color.WHITE,alpha))


func bird_light(on: CanvasItem) -> void:
	if frame < 12:
		return
	var f := float(frame)
	var k := wingspan(f)
	var alpha := bird_alpha()
	# The halo opens with the wings; the first ember only warms its surroundings.
	var open := smoothstep(12.,30.,f)
	glow(on, caster, chest(f), (150.+294.*open)*k, ORANGE, .42*alpha)
	for side: float in [-1.,1.]:
		glow(on, caster, chest(f)+Vector2(side*206.,-66.)*k, 235.*k, ORANGE, .3*open*(1.-smoothstep(44.,50.,f)))


func crown_light(on: CanvasItem) -> void:
	var f := float(frame)
	var k := wingspan(f)
	var pulse := smoothstep(25.,31.,f)*(1.-smoothstep(40.,46.,f))
	glow(on, caster, chest(f), 123.*k, GOLD, .53*pulse)
	star(on, caster, chest(f), 33.*pulse*k, HOT, .85, .2)
	if charge and frame >= 27 and frame <= 46:
		var crown: Vector2 = chest(f)+Motion.CROWN[frame-27]*.963*k
		glow(on, caster, crown, 150.*k, GOLD, .6*pulse, .55)
		for i in 16:
			var a := i*TAU/16.+.13*f
			star(on, caster, crown+Vector2(81.*cos(a),28.*sin(a)-17.*cos(a))*k, pulse*(7.+5.*cos(i*2.)), HOT)


# --- Contact -----------------------------------------------------------------

func draw_light() -> void:
	var on: CanvasItem = $Light
	if frame >= 58:
		bird_light(on)
	if struck < 0 or frame > 110:
		return
	var t := float(frame-IMPACT)
	var power := smoothstep(4.,13.,t)*(1.-smoothstep(25.,44.,t))
	for side: float in [-1.,1.]:
		glow(on, victim, HIT+Vector2(side*221.,-109.), 391., ORANGE, power*.5)
	# The crest ring opens behind the wings.
	var opacity := smoothstep(2.,8.,t)*(1.-smoothstep(25.,42.,t))
	if opacity <= 0.:
		return
	var k := 1.-pow(1.-clampf((t-1.)/13.,0.,1.),3.)
	var p := HIT-Vector2(0,130.*smoothstep(1.,18.,t)+64.*smoothstep(24.,43.,t))
	var turn := .28*(1.-smoothstep(4.,22.,t))
	stamp(on, curls_atlas, Motion.AUREOLE[0], victim, p, turn, Vector2(k,.88*k), ink(Color.WHITE,opacity))
	if charge:
		stamp(on, curls_atlas, Motion.RING[0], victim, p, turn, Vector2(k,.88*k), ink(LIGHT,opacity))
	for i in 8:
		glow(on, victim, p+Vector2.from_angle(turn+i*TAU/8.)*208.*k*Vector2(1,.88), 53., GOLD, opacity*.57)


func draw_fire() -> void:
	var on: CanvasItem = $Fire
	if frame >= 58:
		bird(on)
	if struck < 0:
		return
	if frame > IMPACT and frame <= 106:
		stamp(on, wings_atlas, held(Motion.WINGS,frame), victim, HIT, 0., Vector2.ONE)
	for s in embers:
		if s.curl:
			var t: float = (frame-s.birth)/s.life
			if t > 0. and t < 1.:
				curl(on, victim, ember(s,t), -1.58+s.side*.28+sin(s.phi+t*5.)*.59,
					(42.+22.*cos(s.phi))*smoothstep(0.,.16,t)*(1.-smoothstep(.39,1.,t)), t)


func draw_spark() -> void:
	var on: CanvasItem = $Spark
	if struck < 0:
		return
	var t := float(frame-IMPACT)
	var power := (1.-pow(1.-clampf(t/8.,0.,1.),3.))*(1.-smoothstep(25.,44.,t))
	var heart := HIT-Vector2(0,138.*smoothstep(20.,43.,t))
	glow(on, victim, heart, 184., GOLD, power*.6)
	glow(on, victim, heart, 71., HOT, power*.7)
	star(on, victim, heart, (57.+9.*sin(t*.38))*power, HOT, 1., .03, 2.28)
	if charge:
		star_chain(on, heart, t)
	flash(on)
	for i in embers.size():
		var s := embers[i]
		var u: float = (frame-s.birth)/s.life
		if s.curl or u <= 0. or u >= 1.:
			continue
		var p := ember(s,u)
		if p.y > 803.:
			continue
		var size := smoothstep(0.,.16,u)*(1.-smoothstep(.39,1.,u))
		glow(on, victim, p, 24.*size, GOLD, .54*size)
		if i % 11 == 0:
			star(on, victim, p, 10.*size)
		else:
			seed_at(on, victim, p, (s.drift-Vector2(0,272.*u)).angle(), size*(8.+5.*cos(s.phi)), [ORANGE,LIGHT,GOLD][i%3])


func ember(s: Dictionary, t: float) -> Vector2:
	return s.from+s.drift*(1.-pow(1.-t,3.))+Vector2(s.side*29.*sin(s.phi+4.*t),-196.*t*t)


# A needle star for the held beat, gone before the flames open.
func flash(on: CanvasItem) -> void:
	if struck > 14:
		return
	var a := float(struck)
	var fade := 1.-smoothstep(2.,13.,a)
	glow(on, victim, HIT, 520., GOLD, .62*fade)
	glow(on, victim, HIT, 250., HOT, .95*(1.-smoothstep(1.,8.,a)))
	if struck < 5:
		var r: float = [400.,455.,360.,170.,60.][struck]
		star(on, victim, HIT, r, HOT, 1., -.06, .83)
	for i in 24:
		var t := (a-1.)/12.
		if t <= 0. or t >= 1.:
			break
		var angle := i*2.39996
		var bias := 1.+.55*cos(angle-DIVE_ANGLE*.4)
		var far := 100.+(1.-pow(1.-t,3.))*(200.+98.*sin(i*6.802))*bias
		var length := (62.+34.*sin(i*3.451))*(1.-smoothstep(.1,1.,t))*bias
		stamp(on, curls_atlas, Motion.SEED[0], victim, HIT+Vector2.from_angle(angle)*far, angle,
			Vector2(length/32.,.62*(1.-t)), ink(HOT if i%2 else GOLD,1.))


# Magic charge: stars run out along both wings to the tips.
func star_chain(on: CanvasItem, heart: Vector2, t: float) -> void:
	for i in 8:
		var u := smoothstep(i*.88,13.+i*.88,t)
		var k := u*(1.-smoothstep(17.+i,32.+i,t))
		for side: float in [-1.,1.]:
			var p := heart+Vector2(side*(93.+35.*i),-(28.+282.*pow(i/7.,2.)))*u
			glow(on, victim, p, 62., GOLD, k*.6)
			star(on, victim, p, (25.+8.*sin(t*.44+i))*k)


# --- The exhaust pile --------------------------------------------------------

func draw_cards() -> void:
	var on: CanvasItem = $Cards
	if frame <= 34 and struck < 0:
		for i in cards:
			feed(on, i)
	if ash_frame >= 0 and ash_frame < 44:
		cinders(on)


# Each spent card shows its back, burns through, and arrives as one fire vane.
func feed(on: CanvasItem, i: int) -> void:
	var t := (frame-1.-i*(2.45 if cards <= 3 else 1.59))/23.
	if t <= 0. or t >= 1.:
		return
	var space := Transform2D(0.,Vector2.ONE*unit,0.,Vector2.ZERO)
	var from := pile/unit
	var end := caster*(Vector2(372,479)+Vector2.from_angle(i*2.4)*51.)/unit
	var bend := from-Vector2(signf(from.x-end.x)*176.,718.+116.*cos(i*1.9))
	var control := caster*Vector2(807,33+116*i)/unit
	var p := from.bezier_interpolate(bend,control,end,t)
	var heading := from.bezier_derivative(bend,control,end,t).angle()
	var burn := smoothstep(.29,.69,t)
	var k := (1.-pow(1.-minf(1.,t*4.),3.))*(1.-smoothstep(.82,1.,t))
	glow(on, space, p, 172.*k, ORANGE, (.24+.42*burn)*k)
	for j in range(1,11):
		var q := from.bezier_interpolate(bend,control,end,maxf(0.,t-j*.011))
		seed_at(on, space, q+Vector2.from_angle(i+j*6.91+frame*.2)*3.*j, heading,
			k*(1.-j/12.)*(5.+10.*burn), [ORANGE,LIGHT,GOLD][j%3])
	if burn < 1.:
		stamp(on, curls_atlas, Motion.CARD[int(burn*16.)], space, p, -.47+.34*sin(t*9.+i)+burn*1.88, Vector2.ONE*k)
	curl(on, space, p, heading, 174.*k*smoothstep(.4,.73,t), t)
	star(on, space, p, 31.*sin(burn*PI)*k, HOT, .91, heading)


func cinders(on: CanvasItem) -> void:
	var space := Transform2D(0.,Vector2.ONE*unit,0.,ash_anchor)
	var f := float(ash_frame)
	var k := (1.-pow(1.-clampf((f+1.)/6.,0.,1.),3.))*(1.-smoothstep(8.,28.,f))
	var p := Vector2(-9.,-46.*(1.-pow(1.-clampf((f+1.)/17.,0.,1.),3.)))
	var burn := smoothstep(6.,20.,f)
	glow(on, space, p, 141., ORANGE, .8*k)
	if burn < 1.:
		stamp(on, curls_atlas, Motion.CARD[int(burn*16.)], space, p, -.21, Vector2.ONE*k*.88)
	for i in 26:
		var t := clampf((f-5.-i%10)/29.,0.,1.)
		var size := sin(PI*t)
		var q := p+Vector2(83.*t*sin(i*13.6+t*4.),-t*(149.+69.*cos(i)))
		if i % 7 == 0:
			curl(on, space, q, -PI/2.+sin(i+t)*.41, 58.*size, t)
		else:
			seed_at(on, space, q, i+t*2., 11.*size, GOLD if t < .45 else ASH, size)
