shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://SakuraMod/scenes/vfx/fourth_act/earth/wood/autumn.gdshaderinc"

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float blink = 0.0;
uniform float bloom = 0.0;

vec3 close_eye(vec3 color, vec2 p, vec2 radius, float slope, vec3 skin) {
	float x = p.x / radius.x;
	float y = p.y + slope * x;
	float mask = clamp(3.79 - 3.0 * (x*x + y*y / (radius.y*radius.y)), 0.0, 1.0);
	float lash = abs(y + 4.0*x*x - 4.0) + 1.2*x*x;
	return mix(color, mix(vec3(0.034, 0.014, 0.008), skin, smoothstep(1.1, 2.1, lash)), blink * mask);
}

void fragment() {
	float edge = leaf_edge(UV2);
	if (edge > 1.15) discard;
	float row = UV.x * 32.0;
	int id = int(row);
	float bias = (fract(row) - 0.5) / 0.42;
	float key = dot(normalize(NORMAL), vec3(-0.48, 0.655, 0.55));
	float tone = clamp((key + bias) * 0.38 + 0.5, 0.0, 1.0);
	vec2 swatch = vec2(tone * 255.0 + 0.5, floor(row) + 0.5);
	vec3 color = texture(pigments, swatch / vec2(textureSize(pigments, 0))).rgb;
	if (UV.y < 1.0) {
		vec4 paint = texture(portrait, UV2);
		color = mix(color, paint.rgb, (1.0 - UV.y) * paint.a);
	}
	if (id == 1 && blink > 0.0) {
		vec2 pixel = UV2 * vec2(1536.0, 2048.0);
		color = close_eye(color, pixel - vec2(793.0, 364.0), vec2(23.0, 12.8), 4.0, vec3(0.97, 0.80, 0.64));
		color = close_eye(color, pixel - vec2(747.0, 376.0), vec2(10.0, 8.8), -2.0, vec3(0.79, 0.51, 0.39));
	}
	if (id == 4 || id == 5 || id == 6 || id == 8) {
		color = mix(color, vec3(0.84, 1.0, 0.33), bloom * 0.135);
	}
	ALBEDO = fade_leaf(color, edge);
}
