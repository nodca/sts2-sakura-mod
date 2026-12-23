shader_type canvas_item;
render_mode unshaded;

// All pieces deform in the original 941 x 1672 illustration coordinates.
uniform int piece; // 0 body, 1 shoulder petals, 2 legs, 3 Santa hat
uniform sampler2D blink : source_color, filter_linear_mipmap;
uniform vec2 hip;
uniform vec2 shift;
uniform vec2 turn; // chest and chin, radians
uniform float shrug;
uniform float phase;
uniform float push;
uniform float attack;
uniform float impact;
uniform float previous_hit;
uniform vec2 recoil;
uniform float closure;
uniform float tension;
uniform float down;
uniform float idle_weight;
varying vec2 pixel;
varying vec4 tint;

float ease(float a,float b,float v){
	float u=clamp((v-a)/(b-a),0.,1.);
	return u*u*(3.-2.*u);
}
vec2 swing(vec2 p,vec2 pivot,float a){
	vec2 d=p-pivot;
	return d*(cos(a)-1.)+vec2(-d.y,d.x)*sin(a);
}
float pulse(float u,float a,float b,float c){
	return ease(a,b,u)*(1.-ease(b,c,u));
}
// One long lift and a smaller echo. The lull spans the loop seam.
float breeze(float q){
	q=mod(q,TAU);
	return pulse(q,0.,1.42,3.46)+.49*pulse(q,3.44,4.39,TAU)-.17;
}
// Outer plumes catch the gust first. The lower joint and inner plumes
// follow through later, without adding any waves along the feather edges.
vec2 drape(vec2 p){
	vec2 root=vec2(460.,716.);
	float span=max(0.,dot(p-root,vec2(-.68,.73)));
	float inner=ease(-105.,180.,dot(p-root,vec2(.73,.68)));
	float a=phase-.00067*span-.205*inner;
	float b=a-.32-.00049*span;
	float lift=breeze(a)+.125*sin(3.*a+.2)+.095*sin(5.*a+.6);
	float curl=breeze(b)+.32*sin(3.*b+.2)+.18*sin(5.*b+.6);
	float train=3.45*ease(42.,290.,span)*lift;
	float tip=2.85*ease(235.,640.,span)*curl;
	float hem=1.5*ease(734.,948.,p.y)*ease(238.,493.,p.x)*(breeze(phase-.28)+.14*sin(3.*phase));
	return swing(p,root,radians(train))
		+swing(p,vec2(275.,921.),radians(tip))
		+swing(p,vec2(537.,719.),radians(hem));
}
float snap(float delay){
	float u=attack-delay;
	return (-.38*pulse(u,0.,165.,280.)+pulse(u,278.,446.,596.)
		-.39*pulse(u,550.,660.,790.)+.09*pulse(u,765.,820.,890.))*(1.-ease(763.,890.,attack));
}
float wave(float t,float delay){
	float u=t-delay;
	return (pulse(u,0.,76.,160.)-.66*pulse(u,140.,210.,309.)
		+.28*pulse(u,286.,358.,450.))*(1.-ease(410.,500.,t));
}
float lag(float delay){
	return wave(impact,delay)+wave(previous_hit,delay)*(1.-ease(0.,110.,impact));
}
vec2 shins(vec2 p,float flex){
	float weight=ease(1352.,902.,p.y);
	float back=ease(516.,460.,p.x);
	vec2 base=p+(hip-recoil)*weight+vec2(10.-14.*back,3.)*sin(PI*weight)*push;
	if(impact<0.)return base;
	// Rotate around planted ankles, blend the two projected limbs at the knee.
	vec2 ankle=vec2(496.,1370.);
	vec2 arc=swing(p,ankle,radians(7.1-2.6*back)*flex);
	vec2 step_at_knee=swing(vec2(549.,1095.),ankle,radians(7.1)*flex);
	vec2 thigh=mix(step_at_knee,recoil,clamp((1095.-p.y)/200.,0.,1.));
	thigh+=vec2(.15,-.18)*(p.x-549.)*flex*ease(905.,1015.,p.y);
	return base+mix(thigh,arc*ease(1365.,1290.,p.y),ease(1062.,1124.,p.y));
}
vec2 dress(vec2 p,float flex){
	float x=p.x,y=p.y;
	vec2 a=p+hip+(swing(p,vec2(552.,661.),turn.x)+shift)*ease(727.,528.,y);
	float drag=lag(24.),kick=lag(55.);
	if(y<650.){
		a+=swing(p,vec2(488.,399.),turn.y-turn.x)*ease(411.,343.,y);
		float feather=ease(365.,417.,y)*ease(536.,470.,y)*ease(541.,478.,x);
		a+=vec2(3.4*push,shrug*(.72+.32*ease(490.,423.,x)))*feather;
		float gust=.18-breeze(phase-.15)+1.8*snap(42.)+1.7*drag;
		a+=vec2(-3.5,2.)*gust*ease(563.,602.,x)*ease(219.,309.,y)*ease(340.,314.,y);
		a+=vec2(6.,-3.)*gust*ease(290.,353.,y)*ease(480.,400.,x)*ease(405.,364.,y);
		a+=vec2(4.,3.)*gust*ease(455.,382.,x)*ease(189.,282.,y)*ease(398.,355.,y);
		a+=vec2(-6.*breeze(phase-.27)+6.*snap(55.)+6.*drag,3.*gust-6.*kick)*ease(573.,619.,x)*ease(238.,188.,y);
		a+=vec2(7.,-5.)*gust*ease(353.,404.,y)*ease(537.,584.,x)*ease(479.,433.,y);
		a+=vec2(-.8,3.1+.21*(x-551.))*tension*ease(269.,294.,y)*ease(326.,302.,y)*ease(515.,543.,x)*ease(578.,562.,x);
	}else{
		a+=drape(p);
		float tail=ease(497.,165.,x)*ease(669.,1175.,y);
		float bend=ease(658.,1001.,y);
		float sway=1.6*snap(95.);
		a+=tail*vec2(-53.,-43.)*snap(100.+(y-870.)*.15);
		a+=bend*(vec2(-8.,-.025*(x-500.))*sway+vec2(-14.,-4.)*push);
		float delayed=lag(40.+(y-775.)*.11);
		a+=vec2(22.*drag+13.*flex,-11.*drag)*bend+vec2(29.*delayed,-48.*delayed-25.*flex)*tail;
		a+=vec2(2.,-18.)*kick*bend*ease(530.,738.,x);
	}
	return a;
}

// The band sits still on her head. Past the fold the cloth hangs free, and the pompom trails it.
vec2 cap(vec2 p){
	vec2 a=p+hip+swing(p,vec2(552.,661.),turn.x)+shift+swing(p,vec2(488.,399.),turn.y-turn.x);
	float band=ease(392.,400.,p.x)*ease(526.,538.,p.y+.8*p.x);
	float loose=ease(442.,398.,p.x)*(1.-band);
	float sway=2.6*breeze(phase-.25)+10.*snap(48.)-9.*lag(38.);
	float trail=2.2*breeze(phase-.7)+8.*snap(92.)-8.*lag(78.);
	// Her own head stops it swinging far forward.
	sway=max(sway,.2*sway);
	trail=max(trail,.2*trail);
	return a+swing(p,vec2(430.,142.),radians(sway))*loose
		+swing(p,vec2(384.,196.),radians(trail))*loose*ease(186.,222.,p.y);
}

void vertex(){
	tint=COLOR;
	pixel=piece==0 ? UV*vec2(800.,1280.)+vec2(0.,96.) :
		(piece==1 ? UV*vec2(160.,112.)+vec2(392.) :
		(piece==2 ? UV*vec2(320.,672.)+vec2(336.,872.) : UV*vec2(256.,160.)+vec2(336.,108.)));
	float flex=recoil.y/56.;
	VERTEX=piece==2 ? shins(pixel,flex) : (piece==3 ? cap(pixel) : dress(pixel,flex));
}

void fragment(){
	vec4 tex=texture(TEXTURE,UV);
	if(piece==0 && pixel.x>522. && pixel.x<574. && pixel.y>296. && pixel.y<348.){
		if(closure>.12){
			vec2 cell=pixel-vec2(516.,290.);
			if(closure>.67)cell.x+=64.;
			tex=texture(blink,cell/vec2(128.,64.));
		}else{
			float eye=ease(533.,543.,pixel.x)*ease(563.,555.,pixel.x)*ease(307.,317.,pixel.y)*ease(339.,332.,pixel.y);
			tex=texture(TEXTURE,UV-vec2(0.,down*idle_weight*eye/1280.));
		}
	}
	if(tension>0. && piece==0){
		float mouth=length((pixel-vec2(565.,370.))/vec2(4.8,2.6));
		tex.rgb=mix(tex.rgb,vec3(.72,.37,.29),tension*pulse(impact,8.,65.,212.)*(1.-smoothstep(.65,1.3,mouth)));
	}
	COLOR=tex*tint;
}
