shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

#include "waterline.gdshaderinc"

void vertex() {
	int id = int(UV.x * 32.0);
	float width = id == 12 ? 0.01475 : 0.0115;
	if (id == 0 || id == 25 || id == 14 || id == 15) width = 0.008;
	if (id == 17 || id == 18 || id == 22 || id == 24) width = 0.007;
	VERTEX += NORMAL * width;
}

void fragment() {
	int id = int(UV.x * 32.0);
	if (id == 16 || id == 19 || id == 20 || id == 21 || id == 23) discard;
	if (tide > 0.0 && waterline(VERTEX.xy) < 0.0) discard;
	vec3 ink = vec3(0.020, 0.078, 0.176);
	if (id == 0 || id == 25) ink = vec3(0.212, 0.141, 0.231);
	if (id == 17) ink = vec3(0.90, 1.0, 1.0);
	if (id == 18) ink = vec3(0.0, 0.396, 0.863);
	ALBEDO = OUTPUT_IS_SRGB ? ink : pow((ink + 0.055) / 1.055, vec3(2.4));
}
