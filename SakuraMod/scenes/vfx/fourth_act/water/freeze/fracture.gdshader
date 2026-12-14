shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
uniform sampler2D frozen;
uniform float split;
uniform float bleach;
void fragment() {
    vec4 c=texture(frozen,UV);
    if(c.a<.4) discard;
    vec3 rgb=c.rgb/c.a;
    if(OUTPUT_IS_SRGB) rgb=pow(rgb,vec3(2.2));
    if(COLOR.r<split*1.83) rgb=vec3(.023,.22,.65);
    if(COLOR.r<split) rgb=vec3(.79,1.15,1.35);
    rgb=mix(rgb,vec3(.69,.95,1.16),bleach);
    ALBEDO=OUTPUT_IS_SRGB?pow(rgb,vec3(1./2.2)):rgb;
}
