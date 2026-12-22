shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;
#include "res://SakuraMod/scenes/vfx/fourth_act/earth/wood/autumn.gdshaderinc"

void vertex() {
	// Match Dryad's Ink widths vertex group. Fine locks and nails need less ink than the mantle.
	int id = int(UV.x * 32.0);
	float width = 0.007;
	if (id == 0) width = 0.0073;
	if (id == 1) width = 0.0058;
	if (id == 2) width = 0.004;
	if (id == 3) width = 0.0045;
	if (id == 8) width = 0.006;
	if (id == 9) width = 0.0006;
	VERTEX += NORMAL * width;
}

void fragment() {
	float edge = leaf_edge(UV2);
	if (edge > 1.15) discard;
	int id = int(UV.x * 32.0);
	vec3 color = vec3(0.009, 0.019, 0.033);
	if (id <= 1 || id == 9) color = vec3(0.11, 0.04, 0.042);
	if (id == 2 || id == 3) color = vec3(0.038, 0.042, 0.025);
	ALBEDO = fade_leaf(color, edge);
}
