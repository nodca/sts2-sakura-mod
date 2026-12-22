shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

#include "rainline.gdshaderinc"

void vertex() {
	int id = int(UV.x * 32.0);
	float width = id == 0 ? 0.002 : (id == 7 || id == 9 ? 0.014 : 0.017);
	VERTEX += NORMAL * width;
}

void fragment() {
	if (rain_edge(UV.x * 32.0) > 1.16) discard;
	ALBEDO = OUTPUT_IS_SRGB ? vec3(0.012, 0.098, 0.255) : vec3(0.001, 0.01, 0.053);
}
