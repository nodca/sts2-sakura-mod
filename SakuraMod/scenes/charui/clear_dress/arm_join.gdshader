shader_type canvas_item;
render_mode unshaded;

// Tapered segments share one silhouette, even when the elbow folds back.
uniform vec2 shoulder;
uniform vec2 elbow;
uniform vec2 wrist;
uniform bool near_arm;

vec2 segment(vec2 p,vec2 a,vec2 b,float base,float tip){
	vec2 axis=b-a;
	float t=clamp(dot(p-a,axis)/dot(axis,axis),0.,1.);
	float r=mix(base,tip,t);
	return vec2(length(p-a-axis*t)-r,t);
}
void vertex(){
	VERTEX=UV*vec2(680.,560.)+vec2(288.,208.);
}

void fragment(){
	vec2 p=UV*vec2(680.,560.)+vec2(288.,208.);
	vec2 upper=segment(p,shoulder,elbow,near_arm?29.:25.,near_arm?20.3:19.);
	vec2 fore=segment(p,elbow,wrist,near_arm?20.3:19.,near_arm?15.5:14.8);
	float d=min(upper.x,fore.x)-1.6*max(0.,1.-abs(upper.x-fore.x)*.12);
	float aa=max(.65,.5*fwidth(d));
	float lit=dot(normalize(vec2(.0001)+vec2(dFdx(d),dFdy(d))),vec2(.66,-.75));
	vec3 skin=near_arm?vec3(1.,.918,.827):vec3(.957,.746,.606);
	vec3 shadow=near_arm?vec3(.977,.764,.61):vec3(.878,.602,.456);
	float shade=max(1.-smoothstep(.12,.24,upper.y),smoothstep(.78,.9,fore.y));
	skin=mix(skin,shadow,max(shade*.7,smoothstep(-6.,-3.,d)*(1.-smoothstep(-.4,.1,lit))));
	skin=mix(skin,vec3(1.,.95,.838),.65*smoothstep(.52,.7,lit)*smoothstep(-8.,-4.,d));
	skin=mix(skin,vec3(.54,.32,.24),smoothstep(-1.5-aa,-1.5+aa,d));
	COLOR*=vec4(skin,1.-smoothstep(-aa,aa,d));
}
