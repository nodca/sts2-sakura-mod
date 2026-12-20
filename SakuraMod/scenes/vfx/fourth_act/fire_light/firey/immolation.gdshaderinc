// Use the same painted coordinates on the body and its inverted ink hull.
uniform float release = 0.0;

float burn_edge(vec2 uv) {
	float wave = sin(uv.x * 25.0 + release * 11.0);
	float eddies = sin(uv.y * 98.0 + wave * 4.0) * cos(uv.x * 112.0 - release * 8.0);
	return uv.y + 1.34 * release + 0.04 * wave + 0.055 * eddies;
}
