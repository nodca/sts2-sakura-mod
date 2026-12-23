shader_type canvas_item;
render_mode unshaded;

// The chibi's Santa hat in her 1254 px canvas. The band stays on her head;
// past the fold the cloth swings once per six-second idle and the pompom trails it.
vec2 swing(vec2 p,vec2 pivot,float a){
	vec2 d=p-pivot;
	return d*(cos(a)-1.)+vec2(-d.y,d.x)*sin(a);
}

void vertex(){
	vec2 p=UV*vec2(420.,270.)+vec2(400.,0.); // QuadMesh is Y up
	float q=TIME*TAU/6.;
	float band=smoothstep(-3.,3.,p.x-511.-.45*(150.-p.y))*smoothstep(88.,100.,p.y);
	float loose=(1.-smoothstep(500.,575.,p.x))*(1.-band);
	float sway=1.1+1.9*sin(q)+.4*sin(2.*q+.6);
	float trail=.8+2.*sin(q-.7)+.5*sin(2.*q-.4);
	VERTEX=p+(swing(p,vec2(560.,40.),radians(sway))
		+swing(p,vec2(488.,100.),radians(trail))*smoothstep(80.,125.,p.y))*loose;
}
