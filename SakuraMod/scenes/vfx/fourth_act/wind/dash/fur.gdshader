shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled;

uniform float charge = 0.0;
uniform float scatter = 0.0;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec3 palette(int slot, vec3 n) {
	float light = dot(n, normalize(vec3(-0.38, 0.87, 0.45)));
	float lit = smoothstep(0.14, 0.18, light);
	float rim = smoothstep(-0.54, -0.48, light);
	float sheen = smoothstep(0.74, 0.78, light);
	if (slot == 0 || slot == 1 || slot == 10) {
		vec3 shade = mix(vec3(0.49, 0.46, 0.75), vec3(0.68, 0.66, 0.99), rim);
		vec3 c = mix(shade, vec3(0.895, 0.87, 1.0), lit);
		c += vec3(0.068, 0.073, 0.0) * sheen;
		if (slot == 1) c *= vec3(0.76, 0.75, 0.91);
		if (slot == 10) c = mix(c, vec3(0.976, 0.938, 1.0), 0.58);
		return c;
	}
	if (slot == 2 || slot == 3 || slot == 9) {
		vec3 plum = mix(vec3(0.38, 0.24, 0.41), vec3(0.56, 0.39, 0.58), rim);
		plum = mix(plum, vec3(0.76, 0.6, 0.75), lit);
		return slot == 3 ? plum * vec3(0.76, 0.69, 0.79) : plum;
	}
	if (slot == 4) return vec3(0.115, 0.055, 0.208);
	if (slot == 5) return mix(vec3(0.26, 0.1, 0.5), vec3(0.68, 0.47, 1.0), rim);
	if (slot == 6) return vec3(1.0);
	if (slot == 8) return mix(vec3(0.52, 0.45, 0.8), vec3(0.76, 0.72, 1.0), lit);
	return mix(slot == 7 ? vec3(0.21, 0.83, 0.83) : vec3(0.12, 0.51, 0.66), vec3(0.9, 1.0, 1.0), charge);
}

void fragment() {
	vec3 c = palette(int(UV.x * 16.0), normalize(NORMAL));
	if (scatter > 0.0) {
		float edge = point.x + 0.23 * sin(point.y * 14.0) + 4.1 - 8.8 * scatter;
		if (edge < 0.0) discard;
		c = mix(c, vec3(0.75, 1.0, 0.99), 1.0 - smoothstep(0.0, 1.3, edge));
	}
	ALBEDO = OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}
