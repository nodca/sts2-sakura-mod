shader_type canvas_item;
render_mode unshaded;

// A balloon blown out of air: Float's own gores, garnet seams and lozenges, thin enough to
// see through. Drawn on a polygon in units of its half height, crown at y = -1.

uniform float turn = 0.0;
// How much cloth there is to see: 1 for the whole-body envelope, more for the small one.
uniform float body = 1.0;
// 0 to 1: each gore parts from the middle to its seams, lowest first.
uniform float thin = 0.0;
// 0 to 1: a band of light crossing from the foot to the crown.
uniform float sheen = 0.0;

const float GORES = 6.0;
const float MIDDLE = -0.28;
const float GIRTH = 0.72;
const float MOUTH = 0.96;
varying vec2 p;

void vertex() {
	p = VERTEX;
}

float half_width(float y) {
	if (y < MIDDLE) {
		float s = (MIDDLE - y) / GIRTH;
		return GIRTH * sqrt(max(1.0 - s * s, 0.0));
	}
	return mix(0.14, GIRTH, 0.5 + 0.5 * cos(min((y - MIDDLE) / (MOUTH - MIDDLE), 1.0) * PI));
}

vec4 over(vec4 under, vec3 colour, float a) {
	float whole = a + under.a * (1.0 - a);
	return vec4(mix(under.rgb * under.a, colour, a) / max(whole, 0.0001) * (whole > 0.0 ? 1.0 : 0.0), whole);
}

void fragment() {
	float aa = max(fwidth(p.x), 0.0001);
	float w = half_width(p.y);
	float u = clamp(p.x / max(w, 0.001), -0.999, 0.999);
	// The mouth is round, seen a little from above.
	float side = w - abs(p.x);
	float edge = min(side * aa / max(fwidth(side), aa), MOUTH - 0.045 * u * u - p.y);
	float inside = clamp(edge / aa + 0.5, 0.0, 1.0);
	float angle = asin(u);
	float gore = (angle + turn) * GORES / PI;
	float off_seam = 1.0 - abs(fract(gore) - 0.5) * 2.0;
	float seam = off_seam * 0.5 * PI / GORES * cos(angle) * w;

	float gone = clamp(thin * 1.7 - 0.35 * (1.0 - p.y), 0.0, 1.0);
	float cloth = 1.0 - smoothstep(1.0 - gone, 1.0 - gone + 0.04, off_seam + 0.0001) * step(0.001, gone);

	float key = -0.62 * u - 0.55 * (p.y - MIDDLE);
	vec3 colour = mix(vec3(0.72, 0.74, 0.98), vec3(1.0, 0.86, 0.70), smoothstep(-0.46, -0.44, key));
	colour = mix(colour, vec3(1.0, 0.97, 0.86), smoothstep(0.02, 0.04, key));
	float a = (mod(floor(gore), 2.0) < 0.5 ? 0.15 : 0.25) + 0.20 * smoothstep(0.80, 0.82, abs(u));
	vec4 c = vec4(colour, min(a * body, 0.94) * cloth);

	float band = abs(p.y + 0.5 * p.x - mix(1.5, -1.6, sheen));
	c = over(c, vec3(1.0, 1.0, 0.95), 0.5 * (1.0 - smoothstep(0.10, 0.11, band)) * cloth);
	vec2 q = (p - vec2(0.0, MIDDLE)) / GIRTH;
	float arc = atan(q.y, q.x);
	float gleam = (1.0 - smoothstep(0.045, 0.045 + aa, abs(length(q) - 0.80) * (1.0 + 2.2 * abs(arc + 2.45))))
		* (1.0 - smoothstep(0.55, 0.56, abs(arc + 2.45)));
	c = over(c, vec3(1.0), 0.88 * gleam * cloth);

	vec3 garnet = vec3(0.66, 0.17, 0.28);
	float line = 0.0018 + aa * 0.5;
	float hold = 1.0 - smoothstep(0.86, 1.0, gone);
	c = over(c, garnet, 0.85 * hold * (1.0 - smoothstep(line, line + aa, seam)));
	float lozenge = seam / 0.030 + abs(p.y - 0.24) / 0.060;
	c = over(c, garnet, hold * (1.0 - smoothstep(1.0, 1.0 + aa * 30.0, lozenge)));
	c = over(c, vec3(1.0, 0.98, 0.88), 0.9 * hold * (1.0 - smoothstep(0.016, 0.016 + aa, edge)));
	c = over(c, garnet, hold * (1.0 - smoothstep(line, line + aa, edge)));
	COLOR = vec4(c.rgb, c.a * inside * COLOR.a);
}
