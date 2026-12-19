shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

uniform float scatter = 0.0;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	int slot = int(UV.x * 16.0);
	if (slot < 4 || slot == 9 || slot == 10) VERTEX += NORMAL * 0.021;
}

void fragment() {
	int slot = int(UV.x * 16.0);
	if (slot >= 4 && slot != 9 && slot != 10) discard;
	if (scatter > 0.0 && point.x + 0.23 * sin(point.y * 14.0) + 4.1 - 8.8 * scatter < 0.4) discard;
	vec3 ink = vec3(0.16, 0.085, 0.26);
	ALBEDO = OUTPUT_IS_SRGB ? ink : pow((ink + 0.055) / 1.055, vec3(2.4));
}
