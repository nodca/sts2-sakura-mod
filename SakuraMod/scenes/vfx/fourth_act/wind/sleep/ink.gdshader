shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

uniform float scatter = 0.0;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	int id = int(UV.x * 16.0);
	float width = (id == 3 || id == 4 || id == 7 || id == 8) ? 0.014 : 0.019;
	if (id == 5 || id == 10) width = 0.0;
	VERTEX += NORMAL * width;
	// Recess limb ink so overlapping joints read as a continuous contour.
	if (id == 0) VERTEX.z -= 0.12;
}

void fragment() {
	// She turns to powder from the feet up, along a ragged edge.
	float edge = point.y + 0.20 * sin(point.x * 11.0) + 0.12 * sin(point.x * 27.0 + point.y * 9.0) + 5.4 - 11.0 * scatter;
	if (scatter > 0.0 && edge < 0.0) discard;
	int id = int(UV.x * 16.0);
	if (id == 5 || id == 10) discard;
	vec3 c = id == 6 ? vec3(0.14, 0.16, 0.32) : vec3(0.076, 0.128, 0.32);
	if (id == 3 || id == 4) c = vec3(0.13, 0.31, 0.57);
	ALBEDO = OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}
