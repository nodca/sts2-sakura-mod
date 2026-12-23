shader_type spatial;
render_mode unshaded, fog_disabled;

uniform bool blade;
uniform bool polished;
uniform float fire;
uniform float gleam;
// How much of the blade is free of its chains, from the point up, and a clock for its heat.
uniform float bared;
uniform float pulse;
uniform float spent;

void fragment() {
    vec3 col = COLOR.rgb;
    vec3 n = normalize(NORMAL);
    float k = dot(n, vec3(-.34,.38,.86));
    vec3 tint = mix(vec3(.72,.66,.77), vec3(.89,.86,.98), smoothstep(.1,.19,k));
    tint = mix(tint,vec3(1.),smoothstep(.19,.52,k));
    if (!polished) col *= tint + vec3(.06,.035,.04)*smoothstep(.86,.90,k);
    if (blade) {
        float t = UV.x + n.x * .4;
        float band = .09*smoothstep(.37,.46,t) + .91*smoothstep(.46,.464,t) - smoothstep(.527,.531,t)
            + .65*(smoothstep(.55,.553,t) - smoothstep(.563,.565,t));
        col = mix(col,vec3(1.,.99,1.), (1. - UV.y)*band);
        // Red-hot at the edge of what is still bound, near white at the point.
        float front = bared * 1.08 - (1. - UV.x);
        float free = smoothstep(0., .02, front);
        float wave = .5 + .5*sin(UV.x*26. + pulse*7.);
        vec3 hot = mix(vec3(1.,.05,.01), vec3(1.,.30,.03), smoothstep(.05,.6,front + .05*wave));
        col = mix(col, hot, fire * free * (1. - UV.y) * .92);
        col = mix(col, vec3(1.,.80,.35), fire * free * smoothstep(.46,.47,t) * (1. - smoothstep(.53,.54,t)) * .85);
        col += vec3(1.,.65,.23)*fire*(1.-smoothstep(.03,.13,abs(UV.x - gleam)));
    }
    col *= mix(vec3(1.), vec3(.52,.57,.7), spent);
    if (OUTPUT_IS_SRGB) {
        col=mix(12.92*col,1.055*pow(col,vec3(1.0/2.4))-.055,step(vec3(.0031308),col));
    }
    ALBEDO = col;
}
