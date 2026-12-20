uniform float tide = 0.0;

// View-space XY matches Blender's front orthographic XZ and the baked foam.
float waterline(vec2 p) {
	float phase = tide * 17.0;
	return p.y + 0.14 * sin(p.x * 4.2 + phase) + 0.065 * sin(p.x * 13.6 + phase)
		+ 5.43 - 11.55 * tide;
}
