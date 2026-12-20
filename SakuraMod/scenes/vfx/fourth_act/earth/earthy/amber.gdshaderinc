// The skin and the reverse hull must open along the same cracks.
uniform float dissolve = 0.0;

vec3 paint(vec3 rgb) {
	vec3 c = rgb / 255.0;
	return OUTPUT_IS_SRGB ? c : pow((c + 0.055) / 1.055, vec3(2.4));
}

// RG: 16-bit release time at the Voronoi site. B: distance to the fault.
// Sample the site without filtering so an entire facet vanishes together.
uniform sampler2D faults : filter_linear, repeat_disable;
vec2 vein(vec2 uv) {
	ivec2 dims = textureSize(faults,0);
	ivec2 pixel = clamp(ivec2(uv*vec2(dims)),ivec2(0),dims-ivec2(1));
	vec2 site = texelFetch(faults,pixel,0).rg;
	float life = site.r + site.g / 255.0;
	return vec2(dissolve-life, textureLod(faults,uv,0.0).b*0.2);
}

vec3 amber(vec3 colour, vec2 fault) {
	float age = fault.x;
	float rim = age * 0.121 + 0.053 - fault.y;
	float vein_glow = clamp(64.0*rim+0.47,0.0,1.0);
	float shine = clamp(8.3*age+1.24,0.0,1.0);
	float flash = max(clamp(122.0*rim-1.87,0.0,1.0), shine);
	float show = clamp(dissolve*21.0,0.0,1.0) * clamp(age*5.2+2.49,0.0,1.0);
	vec3 gold = mix(paint(vec3(255,171,41)),paint(vec3(255,249,183)),flash);
	colour = mix(colour,paint(vec3(255,221,139)),clamp(dissolve*5.0-1.65,0.0,1.0));
	return mix(colour, gold, max(vein_glow,shine)*show);
}
