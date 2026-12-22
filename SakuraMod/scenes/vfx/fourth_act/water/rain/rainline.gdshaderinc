uniform float release = 0.0;

// Surface U packs the ramp index and a rippled height in the bind pose.
float rain_edge(float row) {
	return (fract(row) - 0.071) / 0.858 + 1.32 * release;
}
