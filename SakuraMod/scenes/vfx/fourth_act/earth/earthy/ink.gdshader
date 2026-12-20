shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;
#include "amber.gdshaderinc"

void vertex() {
	// Outline weight is baked into the alpha channel, not a duplicate hull.
	VERTEX += NORMAL * (COLOR.a * 0.015);
}

void fragment() {
	int id = int(UV.x*32.0);
	if (id >= 4 && id <= 9) discard;
	vec3 c = paint(vec3(57,32,42));
	if (id == 1 || id == 14 || (id >= 18 && id <= 21)) c = paint(vec3(35,23,36));
	if (id == 2 || id == 3 || id == 13 || id == 22 || id == 24) c = paint(vec3(83,48,50));
	if (dissolve > 0.0) {
		vec2 fault = vein(UV2);
		if (fault.x > 0.0) discard;
		c = amber(c,fault);
	}
	ALBEDO = c;
}
