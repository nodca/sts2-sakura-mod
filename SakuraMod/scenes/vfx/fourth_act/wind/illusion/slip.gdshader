shader_type canvas_item;
render_mode unshaded;

// A reflection losing its mirror: the image slips apart in slanted bands, each thinning away.

uniform float slip = 0.0;

void fragment() {
	float bands = 13.0;
	float across = (UV.y + UV.x * 0.22) * bands;
	float band = floor(across);
	float side = mod(band, 2.0) * 2.0 - 1.0;
	float late = fract(sin(band * 12.99) * 437.5) * 0.35;
	float t = clamp((slip - late) / (1.0 - late), 0.0, 1.0);
	vec4 image = texture(TEXTURE, vec2(UV.x - side * (0.04 * step(0.001, slip) + 0.17 * t * t), UV.y));
	float middle = abs(fract(across) - 0.5) * 2.0;
	float aa = max(fwidth(across) * 2.0, 0.0001);
	float left = 1.0 - smoothstep(1.02 - t * 1.05 - aa, 1.02 - t * 1.05, middle);
	image.rgb = mix(image.rgb, vec3(0.93, 0.86, 1.0) * image.a, step(1.0 - t * 1.05 - 0.10, middle) * step(0.001, slip) * 0.8);
	COLOR = vec4(image.rgb, image.a * left);
}
