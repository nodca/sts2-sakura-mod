shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;

#include "res://SakuraMod/scenes/vfx/fourth_act/fire_light/firey/immolation.gdshaderinc"

void vertex() {
	int id = int(UV.x * 32.0);
	float width = 0.009;
	if (id == 1 || id == 2 || id == 11) width = 0.0063;
	if (id == 3) width = 0.006;
	if (id == 5 || id == 6) width = 0.0108;
	if (id == 10 || id == 12 || id == 13 || id == 15) width = 0.0;
	VERTEX += NORMAL * width;
	if (id == 5) VERTEX.z -= 0.026;
	if (id == 0 || id == 14) VERTEX.z -= 0.009;
}

void fragment() {
	int id = int(UV.x * 32.0);
	if (id == 10 || id == 12 || id == 13 || id == 15) discard;
	if (release > 0.01 && (release > 0.998 || burn_edge(UV2) > 1.15)) discard;
	vec3 c = vec3(0.495, 0.153, 0.090);
	if (id == 3) c = vec3(0.747, 0.127, 0.044);
	if (id == 5 || id == 6) c = vec3(0.462, 0.165, 0.09);
	if (id == 1 || id == 2) c = vec3(0.574, 0.182, 0.055);
	ALBEDO = OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}
