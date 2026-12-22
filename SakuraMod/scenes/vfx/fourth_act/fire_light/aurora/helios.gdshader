shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

void fragment() {
    // Helios carries the linear enamel colours painted on the original facets.
    ALBEDO = OUTPUT_IS_SRGB ? 1.055*pow(COLOR.rgb,vec3(1.0/2.4))-0.055 : COLOR.rgb;
}
