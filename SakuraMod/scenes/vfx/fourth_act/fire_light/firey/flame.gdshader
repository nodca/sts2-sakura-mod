shader_type canvas_item;
render_mode unshaded;
// Bends the one strip of flame.gd into every tongue. Per instance: INSTANCE_CUSTOM is length, width, hook
// and sway, and the red of its colour the wash. No length makes a disc. Anything else drawn passes through.

const vec3 PAPER = vec3(1.0, 0.969, 0.839);
const vec3 GOLD = vec3(1.0, 0.796, 0.239);
const vec3 ORANGE = vec3(0.973, 0.439, 0.102);
const vec3 CHAR = vec3(0.639, 0.129, 0.059);
const vec3 LINE = vec3(0.271, 0.063, 0.043);
const vec2 LAMP = vec2(-0.6, -0.8);
const float EDGE = 2.6;

vec2 spine(float u, vec4 lick) {
	float off = lick.z * (0.46 * u * u * u - 0.20 * sin(PI * u)) + 0.07 * sin(u * 5.0 - lick.w) * u;
	return lick.x * vec2(u - 0.16 * abs(lick.z) * pow(u, 4.0), off);
}

void vertex() {
	vec4 lick = INSTANCE_CUSTOM;
	if (lick.y > 0.0) {
		int wash = int(COLOR.r * 4.0 + 0.5);
		float v = VERTEX.x;
		float side = sign(VERTEX.y);
		bool fringe = abs(VERTEX.y) > 1.5;
		vec3 near = wash == 0 ? LINE : (wash == 1 ? ORANGE : (wash == 2 ? GOLD : PAPER));
		vec3 far = wash == 0 ? LINE : (wash == 1 ? CHAR : (wash == 2 ? ORANGE : GOLD));
		float share = wash < 2 ? 1.0 : (wash == 2 ? 0.70 : 0.36);
		float soft = fringe ? 1.2 : 0.0;
		vec3 paint = near;
		if (lick.x <= 0.0) {
			float radius = lick.y * (wash < 2 ? 1.0 : (wash == 2 ? 0.86 : 0.56)) + (wash == 0 ? EDGE : 0.0) + soft;
			VERTEX = LAMP * lick.y * (wash < 2 ? 0.0 : (wash == 2 ? 0.05 : 0.13)) + radius * vec2(-cos(PI * v), side * sin(PI * v));
		} else {
			// Small drops take a finer line.
			float edge = EDGE * clamp(lick.y / 11.0, 0.5, 1.0);
			float u = mix(wash < 2 ? 0.0 : (wash == 2 ? 0.05 : 0.10), wash < 2 ? 1.0 : (wash == 2 ? 0.86 : 0.64), v);
			vec2 along = normalize(spine(u + 0.01, lick) - spine(u - 0.01, lick));
			// Round at the foot, fullest a third of the way up, drawn out to a point.
			float width = lick.y * share * sqrt(min(v / 0.14, 1.0)) * pow(max(1.0 - v, 0.0), 1.05) * (0.62 + 1.45 * v);
			vec2 at = spine(u, lick);
			if (wash == 0) {
				at += along * edge * (v < 0.001 ? -1.0 : (v > 0.999 ? 1.6 : 0.0));
				width += v > 0.999 ? 0.4 : edge;
			}
			VERTEX = at + vec2(-along.y, along.x) * side * (width + soft);
			paint = mix(near, far, smoothstep(0.30, 0.95, v));
		}
		COLOR = vec4(paint, fringe ? 0.0 : 1.0);
	}
}
