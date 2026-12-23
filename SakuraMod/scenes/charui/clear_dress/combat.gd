extends Node2D

const Motion := preload("motion_flow.gd")
const ATTACK_SPEED := 0.8
const GRIP_DISTANCE := 128.37
const WAIST := Vector2(552, 661)

@onready var player: AnimationPlayer = $AnimationPlayer
@onready var canvas: Node2D = $Canvas
@onready var body: ShaderMaterial = $Canvas/Body.material
@onready var hat: ShaderMaterial = $Canvas/Hat.material
@onready var collar: ShaderMaterial = $Canvas/Collar.material
@onready var legs: ShaderMaterial = $Canvas/Legs.material
@onready var staff: Node2D = $Canvas/Staff
@onready var near_hand: Sprite2D = $Canvas/NearHand
@onready var far_hand: Sprite2D = $Canvas/FarHand
@onready var fingers: Sprite2D = $Canvas/Fingers
@onready var card: Sprite2D = $Canvas/card
@onready var spark: Node2D = $Canvas/spark

var look_target := Vector2.ZERO
var gaze_angle := 0.0
var idle_weight := 1.0
var wind_time := 0.0
var current := &"idle_loop"
var previous := &"idle_loop"
var elapsed := 0.0
var previous_time := 0.0
var pose := PackedFloat32Array()
var outgoing := PackedFloat32Array()

func _ready() -> void:
	player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	player.animation_started.connect(_start)
	spark.position = Motion.contact_tip(460)
	var arc := PackedVector2Array()
	for ms in range(280,461,5):
		arc.append(Motion.contact_tip(ms))
	$Canvas/ribbon.path = arc
	player.play(&"idle_loop")
	_process(0.)

func _start(clip: StringName) -> void:
	player.speed_scale = ATTACK_SPEED if clip == &"Attack" else 1.
	previous = current
	previous_time = elapsed
	current = &"Hit" if clip == &"Death" else clip
	elapsed = 0.
	outgoing = pose

func _process(delta: float) -> void:
	if not player.is_playing():
		return
	wind_time = fposmod(wind_time + delta, 6.4)
	player.advance(delta)
	if $Fallen.visible:
		return
	elapsed = player.current_animation_position * 1000.
	var attack := elapsed if current == &"Attack" else -1.
	var hit := elapsed if current == &"Hit" else -1.
	var repeat := previous_time + hit if previous == &"Hit" and hit >= 0. else -1.
	_aim_idle(delta)
	_pose(attack,hit,repeat)
	_cast(attack)

func _aim_idle(delta: float) -> void:
	var offset := look_target - (canvas.position + Vector2(551,324))
	var pitch := offset.angle() if offset.x > 0. else 0.
	gaze_angle = lerpf(gaze_angle, clampf(pitch,-.18,.31), 1.-exp(-delta*10.))
	var resting := current == &"idle_loop"
	idle_weight = move_toward(idle_weight,1. if resting else 0.,delta*(6. if resting else 16.))
	body.set_shader_parameter("down", clampf(21.*sin(gaze_angle),-3.,5.))
	body.set_shader_parameter("idle_weight", idle_weight)

func _pose(attack: float,hit: float,repeat: float) -> void:
	var q := wind_time * TAU / 6.4
	var relax := 1.-smoothstep(0.,148.,attack)+smoothstep(680.,890.,attack)
	var breath := (sin(2*q-.4)+.18*sin(4*q-.8)+.22*sin(q+.7))*relax
	var push := smoothstep(286.,458.,attack)*(1.-smoothstep(551.,802.,attack))
	pose = Motion.sample(Motion.SWING,attack)
	pose[1] += 1.6*sin(q)*relax
	pose[2] -= 1.3*breath
	pose[3] += (.4*sin(2*q-1.)+.18*sin(q))*relax
	pose[4] += (.64*sin(q+.35)+.58*sin(2*q-1.64))*relax
	pose[5] += (2.7*sin(2*q-1.12)+1.6*sin(q))*relax
	pose[6] -= (5.6*sin(2*q-.73)+1.2*sin(q))*relax
	pose[7] += (.88*sin(2*q-1.58)+.40*sin(q+.15))*relax
	pose[8] += relax*.45*sin(2*q-1.)
	pose[9] = .58*pose[9]+.42*(pose[7]-4.38)+relax*.96*sin(2*q-.96)
	pose[10] -= 1.9*breath
	var guard := 0.
	var recoil := Vector2.ZERO
	if hit >= 0.:
		var hurt := Motion.reaction(hit,repeat)
		guard = maxf(0., -hurt[6]/150.)
		recoil = Vector2(hurt[1],hurt[2])
		for i in range(1,pose.size()):
			pose[i] += hurt[i]
	# Cross-clip interruptions blend the pose, never the FX or the shaft length.
	if not outgoing.is_empty() and previous != &"idle_loop" and current != &"idle_loop" and repeat < 0. and elapsed < 105.:
		for i in range(1,pose.size()):
			pose[i] = lerpf(outgoing[i],pose[i],smoothstep(0.,105.,elapsed))
	var hip := Vector2(pose[1],pose[2])
	var lean := deg_to_rad(pose[3])
	var chin := deg_to_rad(pose[4])+clampf(.56*gaze_angle,-.096,.166)*idle_weight
	var shift := Vector2(1.65*sin(2*q-.96)*relax,-4.*breath)
	var shrug := pose[10]
	for layer: ShaderMaterial in [body,hat,collar,legs]:
		layer.set_shader_parameter("hip",hip)
		layer.set_shader_parameter("shift",shift)
		layer.set_shader_parameter("turn",Vector2(lean,chin))
		layer.set_shader_parameter("shrug",shrug)
		layer.set_shader_parameter("push",push)
		layer.set_shader_parameter("phase",q)
		layer.set_shader_parameter("attack",attack)
		layer.set_shader_parameter("impact",hit)
		layer.set_shader_parameter("previous_hit",repeat)
		layer.set_shader_parameter("recoil",recoil)
	var tension := maxf(_flinch(hit),_flinch(repeat))
	var blink := 0.
	for start: float in [1.15,4.91]:
		blink += smoothstep(0.,.065,wind_time-start)*(1.-smoothstep(.098,.18,wind_time-start))
	body.set_shader_parameter("closure",maxf(tension,blink*relax))
	body.set_shader_parameter("tension",tension)

	staff.position = Vector2(pose[5],pose[6])
	staff.rotation = deg_to_rad(pose[7])
	near_hand.position = staff.position
	near_hand.rotation = deg_to_rad(pose[8])
	far_hand.position = staff.transform * Vector2(0,-GRIP_DISTANCE)
	far_hand.rotation = deg_to_rad(pose[9])
	fingers.position = far_hand.position
	fingers.rotation = staff.rotation - atan2(9.8,128.)
	var root := WAIST+hip+shift
	var near_base := root+(Vector2(488,469)-WAIST).rotated(lean)+Vector2(3.4*push,.72*shrug)*smoothstep(0.,63.,53.)
	var far_base := root+(Vector2(539,466)-WAIST).rotated(lean)+Vector2(pose[11],shrug*.38+10.*(1.-smoothstep(50.,170.,attack)+smoothstep(635.,805.,attack)))
	_arm($Canvas/NearArm,$Canvas/NearCuff,near_base,near_hand.transform*Vector2(-37,3),
		168.-14.*guard,119.,near_hand.rotation+deg_to_rad(15.))
	_arm($Canvas/FarArm,$Canvas/FarCuff,far_base,far_hand.transform*Vector2(-35.8,45),
		170.-54.*guard,113.-6.*guard,far_hand.rotation-deg_to_rad(52.))

func _flinch(ms: float) -> float:
	return smoothstep(0.,32.,ms)*(1.-smoothstep(187.,275.,ms))

func _arm(mesh: MeshInstance2D,cuff: Sprite2D,shoulder: Vector2,wrist: Vector2,
		upper: float,lower: float,hand_angle: float) -> void:
	var reach := wrist-shoulder
	var d := reach.length()
	var turn := acos(clampf((d*d+upper*upper-lower*lower)/(2*d*upper),-1.,1.))
	var elbow := shoulder+Vector2.from_angle(reach.angle()+turn)*upper
	mesh.material.set_shader_parameter("shoulder",shoulder)
	mesh.material.set_shader_parameter("elbow",elbow)
	mesh.material.set_shader_parameter("wrist",wrist)
	cuff.position = wrist
	cuff.rotation = lerp_angle((wrist-elbow).angle(),hand_angle,.19)

func _cast(ms: float) -> void:
	$Canvas/ribbon.phase = (ms-280.)/5.
	var reveal := smoothstep(186.,322.,ms)
	var power := smoothstep(460.,550.,ms)
	var leave := smoothstep(520.,674.,ms)
	card.position = spark.position+Vector2(39,88)*(1.-reveal)+Vector2(29,-36)*leave
	card.rotation = deg_to_rad(-14.+17.*reveal+9.*power+18.*leave)
	card.scale = Vector2.ONE*.76*(.73+.27*reveal+.06*power-.25*leave)
	card.frame = clampi(roundi((ms-197.)*24./444.),0,24)
	card.self_modulate.a = smoothstep(186.,264.,ms)*(1.-leave)
	spark.sample(ms,staff)
