shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

void vertex() {
	// Finer lines along the garnet seams and around the pinlights.
	int slot = int(UV.x * 8.0);
	float width = slot == 1 || slot == 7 ? 0.011 : 0.021;
	VERTEX += NORMAL * width;
}

void fragment() {
	vec3 ink = vec3(0.245, 0.088, 0.123);
	ALBEDO = OUTPUT_IS_SRGB ? ink : pow((ink + 0.055) / 1.055, vec3(2.4));
}
