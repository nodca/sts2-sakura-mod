shader_type spatial;
render_mode unshaded, fog_disabled;

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float light_up = 0.0;
uniform float release = 0.0;
uniform float blink = 0.0;

void fragment() {
	// Surface UV: material row + a painted local shadow bias. Portrait UV
	// stays attached to the skin, not the camera, as the figure turns.
	float row = UV.x * 32.0;
	int id = int(row);
	float bias = (fract(row) - 0.5) / 0.42;
	float key = dot(normalize(NORMAL), normalize(vec3(-0.47, 0.76, 0.62)));
	float value = id == 8 ? key * 0.49 + bias * 0.74 + 0.063 : key + bias;
	// Same curves as the Blender material ramps, sampled at texel centres.
	float x_ramp = clamp(value * 0.38 + 0.5, 0.0, 1.0);
	vec2 swatch = vec2(x_ramp * 255.0 + 0.5, floor(row) + 0.5);
	ALBEDO = texture(pigments, swatch / vec2(textureSize(pigments, 0))).rgb;
	if (id == 8) {
		ALBEDO = mix(ALBEDO, vec3(0.61, 1.0, 0.69), light_up * 0.22);
	}
	float wash = 1.0 - UV.y;
	if (wash > 0.0) {
		vec4 detail = texture(portrait, UV2);
		ALBEDO = mix(ALBEDO, detail.rgb, wash * detail.a);
		if (id == 2 && blink > 0.0) {
			// The lowered lash follows the same UVs as the painted eye under head turns.
			vec2 eye = UV2 * vec2(1536.0, 2048.0) - vec2(724.0, 442.0);
			float x = eye.x / 22.0;
			float lid = 1.0 - smoothstep(0.82, 1.10, length(vec2(x, eye.y / 11.0)));
			float lash = abs(eye.y - 4.0 + 4.0 * x * x + 1.9 * x);
			vec3 skin = texture(portrait, vec2(UV2.x, 453.0 / 2048.0)).rgb;
			vec3 closed = mix(vec3(0.076, 0.029, 0.016), skin, smoothstep(0.8, 2.2, lash));
			ALBEDO = mix(ALBEDO, closed, blink * lid);
		}
	}
	if (release > 0.0) {
		float edge = UV2.y + 0.042 * sin(25.0 * UV2.x + 10.0 * release) + 1.33 * release;
		if (edge > 1.16) discard;
		ALBEDO = mix(ALBEDO, vec3(0.96, 1.0, 0.78), smoothstep(0.90, 1.15, edge));
	}
}
