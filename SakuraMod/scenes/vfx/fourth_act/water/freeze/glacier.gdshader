shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
uniform float sweep = -14.0;
varying vec3 pos;
void vertex(){
    pos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
}
float band(float t){
    return 0.09 * smoothstep(0.18,0.425,t) + 0.1*smoothstep(.425,.46,t)
        - .15*smoothstep(.54,.55,t) - .015*smoothstep(.55,.64,t)
        + .145*smoothstep(.64,.655,t) - .17*smoothstep(.675,.69,t);
}
void fragment() {
    vec3 col=COLOR.rgb;
    float t=0.5+0.18*(dot(pos,vec3(.66,.86,.15))-sweep);
    if(COLOR.a<.75) col+=(1.0-col)*vec3(.68,1.,1.)*band(t);
    if(OUTPUT_IS_SRGB){
        col=mix(12.92*col,1.055*pow(col,vec3(1.0/2.4))-.055,step(vec3(.0031308),col));
    }
    ALBEDO=col;
}
