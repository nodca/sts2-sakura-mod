shader_type spatial;
render_mode unshaded, fog_disabled;

// UV2 follows the original portrait in the rest pose. glTF flips the mask in UV.y.
uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform float sparkle = 0.0;
uniform float scatter = 0.0;
varying vec3 point;

void vertex() {
	point = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// The Surface UV selects the cel ramp independently of the animation.
vec3 paint(int id, vec3 n) {
	float light = dot(n, normalize(vec3(-0.65, 0.68, 0.42)));
	float dim = smoothstep(-0.48, -0.44, light);
	float key = smoothstep(0.088, 0.126, light);
	float shine = smoothstep(0.66, 0.71, light);
	float glint = smoothstep(0.93, 0.955, dot(n, normalize(vec3(-0.54, 0.54, 0.65))));
	if (id == 0 || id == 2) {
		vec3 c = mix(vec3(0.31, 0.58, 0.86), vec3(0.48, 0.78, 0.95), dim);
		c = mix(c, vec3(0.745, 0.935, 0.98), key);
		c += vec3(0.077, 0.038, 0.012) * smoothstep(0.48, 0.89, light) + vec3(0.046, 0.014, 0.006) * glint;
		return id == 2 ? mix(c, vec3(0.8, 0.95, 1.0), 0.68) : c;
	}
	if (id == 1 || id == 11) {
		vec3 blue = mix(vec3(0.19, 0.38, 0.73), vec3(0.25, 0.56, 0.86), dim);
		blue = mix(blue, vec3(0.40, 0.72, 0.94), key);
		return blue + vec3(0.14, 0.098, 0.04) * smoothstep(0.31, 0.79, light) + vec3(0.085, 0.044, 0.0) * glint;
	}
	if (id == 3 || id == 4) {
		vec3 hair = mix(vec3(0.14, 0.26, 0.65), vec3(0.21, 0.45, 0.86), dim);
		hair = mix(hair, vec3(0.33, 0.67, 0.97), key);
		if (id == 4) hair = mix(hair, vec3(0.56, 0.87, 1.0), 0.45);
		return mix(hair, vec3(0.78, 0.97, 1.0), shine * 0.34 + glint * 0.56);
	}
	if (id == 6 || id == 7) {
		vec3 gold = mix(vec3(0.47, 0.59, 0.78), vec3(0.93, 0.80, 0.58), dim);
		gold = mix(gold, vec3(1.0, 0.93, 0.73), key);
		gold = mix(gold, vec3(1.0, 1.0, 0.90), 0.62 * shine + 0.37 * glint);
		return id == 6 ? mix(gold, vec3(1.0, 1.0, 0.94), sparkle) : gold;
	}
	if (id == 8) return mix(vec3(0.24, 0.45, 0.75), vec3(0.77, 0.84, 0.89), smoothstep(-0.5, 0.7, light));
	if (id == 9) return mix(vec3(0.27, 0.10, 0.46), vec3(0.72, 0.38, 0.81), smoothstep(-0.4, 0.85, light));
	if (id == 10) return vec3(1.0);
	return vec3(0.10, 0.10, 0.29);
}

void fragment() {
	// She turns to powder from the feet up, along a ragged edge.
	float edge = point.y + 0.20 * sin(point.x * 11.0) + 0.12 * sin(point.x * 27.0 + point.y * 9.0) + 5.4 - 11.0 * scatter;
	if (scatter > 0.0 && edge < 0.0) discard;
	vec3 col = paint(int(UV.x * 16.0), normalize(NORMAL));
	float powder = scatter > 0.0 ? 1.0 - smoothstep(0.25, 0.9, edge) : 0.0;
	col = mix(col, vec3(0.88, 0.82, 1.0), powder);
	ALBEDO = OUTPUT_IS_SRGB ? col : pow((col + 0.055) / 1.055, vec3(2.4));
	float wash = 1.0 - UV.y;
	if (wash > 0.0) {
		vec4 detail = texture(portrait, UV2);
		ALBEDO = mix(ALBEDO, detail.rgb, wash * detail.a * (1.0 - powder));
	}
}
