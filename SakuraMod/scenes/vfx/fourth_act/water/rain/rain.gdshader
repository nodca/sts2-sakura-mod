shader_type spatial;
render_mode unshaded, fog_disabled;

#include "rainline.gdshaderinc"
uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D lashes : source_color, filter_linear, repeat_disable;
uniform sampler2D ramps : source_color, filter_linear, repeat_disable;
uniform float blink;
uniform float pearl;

void fragment() {
	float row = UV.x * 32.0;
	float edge = rain_edge(row);
	if (edge > 1.16) discard;
	int id = int(row);
	float key = dot(normalize(NORMAL), vec3(-0.46, 0.645, 0.61));
	vec2 swatch = vec2((key * 0.38 + 0.5) * 255.0 + 0.5, floor(row) + 0.5);
	vec3 color = texture(ramps, swatch / vec2(textureSize(ramps, 0))).rgb;
	vec4 paint = texture(portrait, UV2);
	if (id == 7 && blink > 0.0) {
		// Eye overlay is registered to the face island, not screen coordinates.
		vec2 pixel = UV2 * vec2(textureSize(portrait, 0)) - vec2(186.0, 2594.0);
		vec4 lid = texture(lashes, pixel / vec2(textureSize(lashes, 0)));
		paint.rgb = mix(paint.rgb, lid.rgb, lid.a * blink);
	}
	color = mix(color, paint.rgb, (1.0 - UV.y) * paint.a);
	if ((id == 1 || id == 3 || id == 4 || id == 6) && key > 0.981) {
		color = mix(color, vec3(0.92, 1.0, 1.0), 0.247);
	}
	if (id == 3 || id == 4) {
		color = mix(color, vec3(0.82, 1.0, 1.0), pearl * (id == 4 ? 0.64 : 0.55));
	}
	ALBEDO = mix(color, vec3(0.72, 1.0, 1.0), clamp((edge - 1.016) * 7.1, 0.0, 1.0));
}
