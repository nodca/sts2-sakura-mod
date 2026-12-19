shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

void vertex() {
	int id = int(UV.x * 16.0);
	float width = (id == 3 || id == 4 || id == 7 || id == 8) ? 0.014 : 0.019;
	if (id == 5 || id == 10) width = 0.0;
	VERTEX += NORMAL * width;
	// Recess limb ink so overlapping joints read as a continuous contour.
	if (id == 0) VERTEX.z -= 0.12;
}

void fragment() {
	int id = int(UV.x * 16.0);
	if (id == 5 || id == 10) discard;
	vec3 c = id == 6 ? vec3(0.14, 0.16, 0.32) : vec3(0.076, 0.128, 0.32);
	if (id == 3 || id == 4) c = vec3(0.13, 0.31, 0.57);
	ALBEDO = OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}
