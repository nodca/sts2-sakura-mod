shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

uniform float release = 0.0;

void vertex() {
	int id = int(UV.x * 32.0);
	float width = 0.011;
	if (id == 0 || id == 2 || id == 18) width = 0.012;
	if (id == 6 || id == 12 || id == 5) width = 0.009;
	if (id == 10 || id == 15 || id == 21) width = 0.0;
	VERTEX += NORMAL * width;
	if (id == 0) VERTEX.z -= 0.029;
	if (id == 1 || id == 16 || id == 7 || id == 13) VERTEX.z -= 0.009;
}

void fragment() {
	if (release > 0.0 && UV2.y + 0.042 * sin(25.0 * UV2.x + 10.0 * release) + 1.33 * release > 1.10) discard;
	int id = int(UV.x * 32.0);
	if (id == 15 || id == 21) discard;
	vec3 c = vec3(0.43, 0.287, 0.149);
	if (id == 0 || id == 2) c = vec3(0.454, 0.252, 0.161);
	if (id == 8 || id == 12 || id == 5) c = vec3(0.24, 0.30, 0.134);
	if (id == 1 || id == 7 || id == 16 || id == 13) c = vec3(0.45, 0.312, 0.165);
	ALBEDO = OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}
