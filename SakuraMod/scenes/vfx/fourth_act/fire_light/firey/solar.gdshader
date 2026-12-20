shader_type spatial;
render_mode unshaded, fog_disabled;

#include "res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/immolation.gdshaderinc"

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float heat = 0.0;
uniform float phase = 0.0;
uniform float blink = 0.0;

// Each row is the matching Blender material ramp, sampled at texel centres.
vec3 swatch(float row, float value) {
	float x = clamp(0.5 + 0.38 * value, 0.0, 1.0);
	return texture(pigments, vec2(255.0 * x + 0.5, floor(row) + 0.5) / vec2(256.0, 32.0)).rgb;
}

// Lids follow the cheek through the turn. Two unequal almond shapes, one foreshortened.
vec3 eyelid(vec3 c, vec2 p, bool far_eye) {
	vec2 q = p - (far_eye ? vec2(632.0, 474.0) : vec2(692.0, 457.0));
	float x = q.x / (far_eye ? 16.5 : 36.0);
	float y = q.y + x * (far_eye ? -10.0 : 9.4);
	float radius = far_eye ? 17.0 : 23.0;
	float mask = clamp((1.176 - x*x - y*y/(radius*radius)) * 2.73, 0.0, 1.0);
	float arch = max(0.0, 1.0 - x*x);
	float upper = y + arch * mix(far_eye ? 9.9 : 13.9, -6.3, blink);
	float lower = arch * mix(radius, 6.3, blink) - y;
	float width = arch * (far_eye ? 1.30 : 1.84);
	float iris = clamp(min(upper, lower) * 0.97 + 0.25, 0.0, 1.0);
	vec3 skin = far_eye ? vec3(1.0, 0.847, 0.610) : vec3(1.0, 0.871, 0.638);
	vec3 lash = mix(vec3(0.086, 0.007, 0.015), mix(skin, c, iris), clamp((abs(upper) - width) * 0.85, 0.0, 1.0));
	return mix(c, lash, mask * min(1.0, blink * 5.0));
}

void fragment() {
	// Surface UV: palette index + shadow bias, weight of the local brushwork.
	// Portrait UV: painted on the resting volumes, never projected from the live camera.
	float row = UV.x * 32.0;
	int id = int(row);
	float bias = (fract(row) - 0.5) / 0.42;
	float light = dot(normalize(NORMAL), normalize(vec3(-0.47, 0.76, 0.62)));
	float weight = 1.0 - UV.y;
	float gain = 0.55;
	if (id == 0 || id == 14) gain = 0.23;
	if (id == 5 || id == 6) gain = 0.78;
	if (id == 3) {
		float a = dot(UV2, vec2(-22.0, 46.0)) + phase;
		float flicker = sin(a) + 0.55 * sin(1.60 * a + UV2.x * 39.0);
		bias += 0.11 * flicker;
		gain = 0.16;
	}
	// Hotter pigments take over from the brushwork on fire, ruby and feathers.
	vec2 response = vec2(0.0);
	if (id == 3) response = vec2(0.365, 0.267);
	if (id == 11) response = vec2(0.42, 0.39);
	if (id == 0) response = vec2(0.12, 0.081);
	if (id == 1) response = vec2(0.17, 0.071);
	if (id == 2 || id == 14) response = vec2(0.11, 0.058);
	bias += heat * response.x;
	weight *= 1.0 - heat * response.y;
	vec3 paint = swatch(row, gain * light + bias);
	if (weight > 0.0) {
		vec4 detail = texture(portrait, UV2);
		if (id == 6 && blink > 0.0) {
			vec2 p = UV2 * vec2(1536.0, 2048.0);
			detail.rgb = eyelid(detail.rgb, p, p.x < 651.0);
		}
		paint = mix(paint, detail.rgb, detail.a * weight);
	}
	if (release > 0.01) {
		float edge = burn_edge(UV2);
		if (release > 0.998 || edge > 1.15) discard;
		vec3 flame = mix(vec3(1.0, 0.10, 0.003), vec3(1.0, 0.93, 0.42), smoothstep(1.065, 1.15, edge));
		paint = mix(paint, flame, smoothstep(0.98, 1.10, edge) * min(1.0, release * 15.0));
	}
	ALBEDO = paint;
}
