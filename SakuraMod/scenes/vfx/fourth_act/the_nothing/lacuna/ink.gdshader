shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;

void vertex() {
    VERTEX += NORMAL * (COLOR.a * .0192);
}

void fragment() {
    if (COLOR.a < .001) discard;
    ALBEDO = texture(pigments,vec2(256.5,floor(UV.x*32.)+.5)/vec2(257.,32.)).rgb;
}
