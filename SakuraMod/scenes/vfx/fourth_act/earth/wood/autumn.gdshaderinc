uniform float autumn = 0.0;

float leaf_edge(vec2 uv) {
	return uv.y + autumn * 1.33 + 0.039 * sin(39.0 * uv.x)
		+ 0.016 * sin(151.0 * uv.x + 83.0 * (1.0 - uv.y));
}

vec3 fade_leaf(vec3 color, float edge) {
	return mix(color, vec3(0.92, 1.0, 0.48), clamp(13.0 * edge - 13.68, 0.0, 1.0));
}
