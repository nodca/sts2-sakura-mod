shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

uniform bool torn = false;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	// Finer lines along the garnet seams and around the pinlights.
	int slot = int(UV.x * 8.0);
	float width = slot == 1 || slot == 7 ? 0.011 : 0.021;
	VERTEX += NORMAL * width;
}

void fragment() {
	// The burst canopy, and the ropes up to a ragged end.
	if (torn && point.y > 0.55 + 0.22 * sin(point.x * 9.0)) discard;
	vec3 ink = vec3(0.245, 0.088, 0.123);
	ALBEDO = OUTPUT_IS_SRGB ? ink : pow((ink + 0.055) / 1.055, vec3(2.4));
}
