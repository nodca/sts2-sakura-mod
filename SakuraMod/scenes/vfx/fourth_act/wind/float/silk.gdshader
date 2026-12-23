shader_type spatial;
render_mode unshaded, fog_disabled;

// The Surface UV encodes one palette slot per part, even after skinning.
uniform float radiance = 0.0;
uniform bool torn = false;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec3 paint(vec3 n, int slot) {
	float key = dot(n, normalize(vec3(-0.76, 0.56, 0.36)));
	float light = smoothstep(-0.7, 0.94, key);
	float glint = dot(n, normalize(vec3(-0.44, 0.46, 0.77)));
	if (slot == 0 || slot == 3 || slot == 5) {
		// Curved folds break the terminator into lavender, rose and apricot planes.
		float fold = key + 0.11 * n.y * n.y + 0.05 * abs(n.x - n.y);
		vec3 c = mix(vec3(0.43, 0.43, 0.62), vec3(0.66, 0.62, 0.71), light);
		c = mix(c, vec3(0.78, 0.66, 0.63), smoothstep(-0.31, -0.29, fold));
		c = mix(c, vec3(0.93, 0.76, 0.60), smoothstep(-0.04, -0.02, fold));
		c = mix(c, mix(vec3(1.0, 0.77, 0.53), vec3(1.0, 0.95, 0.81), light),
			smoothstep(0.24, 0.26, fold));
		c += vec3(0.035, 0.04, 0.082) * smoothstep(0.61, 0.63, key);
		if (slot == 5) {
			c = mix(c, vec3(1.0, 0.93, 0.74), 0.22);
		}
		c = mix(c, vec3(1.0, 0.89, 0.69), 0.9 * (1.0 - smoothstep(0.18, 0.205, n.z)));
		float shine = glint - 0.18 * abs(n.x + 0.44) + 0.04 * abs(n.y - 0.46);
		return mix(c, vec3(1.0), smoothstep(0.895, 0.91, shine) * 0.63);
	}
	if (slot == 1) {
		vec3 red = mix(vec3(0.28, 0.055, 0.16), vec3(0.62, 0.13, 0.24), light);
		return red + vec3(0.25, 0.17, 0.18) * smoothstep(0.77, 0.81, key);
	}
	if (slot == 2) {
		vec3 gold = mix(vec3(0.59, 0.26, 0.12), vec3(1.0, 0.7, 0.24), smoothstep(-0.2, -0.16, key));
		gold = mix(gold, vec3(1.0, 0.89, 0.52), smoothstep(0.43, 0.47, key));
		return mix(gold, vec3(1.0, 1.0, 0.9), smoothstep(0.86, 0.9, glint));
	}
	if (slot == 4) {
		vec3 gem = mix(vec3(0.15, 0.13, 0.42), vec3(0.34, 0.39, 0.88), light);
		gem += vec3(0.28, 0.23, 0.19) * smoothstep(0.78, 0.81, glint);
		gem += vec3(0.19, 0.42, 0.62) * smoothstep(0.5, 0.54, -n.y);
		return mix(gem, vec3(0.78, 1.0, 0.98), radiance);
	}
	return slot == 6 ? vec3(0.38, 0.21, 0.26) : vec3(1.0);
}

void fragment() {
	// The burst canopy, and the ropes up to a ragged end.
	if (torn && point.y > 0.55 + 0.22 * sin(point.x * 9.0)) discard;
	vec3 col = paint(normalize(NORMAL), int(UV.x * 8.0));
	ALBEDO = OUTPUT_IS_SRGB ? col : pow((col + 0.055) / 1.055, vec3(2.4));
}
