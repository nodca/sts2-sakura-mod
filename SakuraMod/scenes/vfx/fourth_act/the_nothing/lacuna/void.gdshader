shader_type canvas_item;
render_mode unshaded;

// A piece of The Nothing's sphere on its own: the ball she throws and the hole it leaves are
// the same thing, painted like nothing_sphere.gdshader (dark ball, airbrushed corona, no
// outline). It travels along -X. While it closes, its edge tears and what it had taken is
// inked back in broken strokes round it.
uniform float radius_px = 50.0;
uniform float half_px = 100.0;
uniform float flow = 0.0;
uniform float seed = 0.0;
// Draws the trailing side out into a drop.
uniform float tail : hint_range(0.0, 1.0) = 0.0;
// 0 = whole, 1 = shut.
uniform float closing : hint_range(0.0, 1.0) = 0.0;
// Light of the blow in the corona.
uniform float flare : hint_range(0.0, 1.0) = 0.0;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;
uniform vec3 deep : source_color = vec3(0.022, 0.03, 0.062);
uniform vec3 shallow : source_color = vec3(0.13, 0.21, 0.36);
uniform vec3 edge_color : source_color = vec3(0.70, 0.94, 1.0);
uniform vec3 corona_color : source_color = vec3(0.16, 0.42, 0.95);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + seed * 7.3) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * half_px;
	float r = length(p);
	vec2 around = p / max(r, 0.001);

	// The drop: behind the ball its outline narrows to a point.
	float behind = max(p.x, 0.0) / radius_px;
	vec2 q = vec2(p.x / (1.0 + 1.3 * tail * step(0.0, p.x)), p.y * (1.0 + 0.55 * tail * behind));
	float reach = length(q);

	// Closing, the edge comes in unevenly.
	float torn = 4.0 * closing * (1.0 - closing);
	float whole = radius_px * (1.0 - closing);
	float size = whole;
	size *= 1.0 + torn * 0.7 * (noise(around * 2.6 + 9.0) - 0.5) + torn * 0.16 * (noise(around * 9.0 + flow) - 0.5);
	float inside = 1.0 - smoothstep(size - 1.2, size + 1.2, reach);
	float rn = clamp(reach / max(whole, 1.0), 0.0, 1.0);

	// Nothing in it but a slow turn of darker and lighter blue.
	float turn = atan(p.y, p.x) + 2.6 * rn - flow * 2.2;
	float drift = noise(vec2(cos(turn), sin(turn)) * 1.7 + rn * 1.5);
	vec3 ball = mix(deep, shallow, pow(rn, 3.0) * (0.55 + 0.45 * drift));
	vec2 h = (p - vec2(0.42, -0.5) * whole) / max(whole * vec2(0.34, 0.2), vec2(1.0));
	ball += vec3(0.55, 0.72, 0.8) * 0.4 * exp(-dot(h, h) * 1.4);

	// The corona, scaled to the ball.
	float width = clamp(radius_px * 0.17, 6.0, 26.0) * (1.0 + 0.9 * flare);
	float out_d = max(reach - size, 0.0) / width;
	float glow = exp(-out_d * out_d * 1.6);
	float rim = exp(-pow(out_d / 0.25, 2.0));
	float spill = exp(-max(size - reach, 0.0) / (width * 0.5)) * inside;
	vec3 light = mix(corona_color, edge_color, clamp(rim + 0.35 * glow + 0.4 * flare, 0.0, 1.0));
	vec3 rgb = mix(light, ball + edge_color * spill * (0.45 + 0.5 * flare), inside);
	float a = mix(glow * mix(0.85, 1.0, flare) * (1.0 - smoothstep(0.93, 1.0, closing)), 1.0, inside);

	// What it took comes back as strokes that follow the retreating edge.
	if (closing > 0.0 && closing < 1.0) {
		float gap = clamp(radius_px * 0.085, 6.0, 13.0);
		float ring = r / gap;
		float row = floor(ring);
		float brush = smoothstep(0.50, 0.58, noise(around * (1.6 + 0.12 * row) + row * 7.3));
		float line = 1.0 - smoothstep(0.10, 0.10 + 1.6 / gap, abs(fract(ring) - 0.5));
		float fresh = exp(-max(r - size, 0.0) / (radius_px * 0.24)) * (1.0 - smoothstep(radius_px * 0.94, radius_px, r));
		float ink = line * brush * fresh * (1.0 - inside) * smoothstep(0.0, 0.15, closing) * (1.0 - smoothstep(0.85, 1.0, closing));
		rgb = mix(rgb, mix(vec3(0.02, 0.03, 0.06), vec3(0.92, 0.98, 1.0), step(0.62, hash(vec2(row, 3.0)))), ink);
		a = max(a, ink);
	}
	COLOR = vec4(rgb, a * alpha * COLOR.a);
}
