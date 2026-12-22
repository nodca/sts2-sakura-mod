// Shared by the pigment and inverse-hull passes. The wave belongs to the
// resting surface and stays on its side of the figure when she turns.
uniform float dissolve = 0.0;
uniform float flash = 0.0;
uniform float day = 0.0;

vec3 paint(vec3 colour) {
    vec3 x = colour / 255.0;
    return OUTPUT_IS_SRGB ? x : pow((x + .055) / 1.055, vec3(2.4));
}

float distance_to_dawn(vec2 uv) {
    vec2 d=vec2(uv.x * 51.0+(1.-uv.y)*36.0,uv.x * 51.0-(1.-uv.y)*36.0);
    vec2 r=abs(fract(d)-.5);
    float alt=.026-.079*max(r.x,r.y)+.045*sin(dot(floor(d),vec2(16.716,5.194)));
    return alt*clamp(dissolve*13.,0.,1.)+1.0 - uv.y + 0.033 * sin(29.0 * uv.x + 8.0 * dissolve)
        + 0.011 * sin(59.0 * uv.x + 8.0 * dissolve) - 1.225 * dissolve;
}

vec3 light_edge(vec3 c, float dawn, float wash) {
    c += paint(vec3(255.,156.,50.)) * (day * wash);
    c = mix(c,paint(vec3(255.,250.,233.)),flash);
    c = mix(c,paint(vec3(255.,135.,54.)),clamp(-12.0*dawn-.25,0.,1.)*clamp(dissolve*13.,0.,1.));
    return mix(c,paint(vec3(255.,250.,202.)),clamp(-33.*dawn-2.36,0.,1.));
}
