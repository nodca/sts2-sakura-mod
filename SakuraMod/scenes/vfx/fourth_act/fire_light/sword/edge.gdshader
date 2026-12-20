shader_type spatial;
render_mode unshaded, fog_disabled;

uniform bool blade;
uniform bool polished;
uniform float fire;
uniform float gleam;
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
        col = mix(col, vec3(1.,.39,.09), fire * (1. - UV.y) * .49);
        col += vec3(1.,.65,.23)*fire*(1.-smoothstep(.03,.13,abs(UV.x - gleam)));
    }
    col *= mix(vec3(1.), vec3(.52,.57,.7), spent);
    if (OUTPUT_IS_SRGB) {
        col=mix(12.92*col,1.055*pow(col,vec3(1.0/2.4))-.055,step(vec3(.0031308),col));
    }
    ALBEDO = col;
}
