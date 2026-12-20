shader_type spatial;
render_mode unshaded, fog_disabled;
#include "amber.gdshaderinc"

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float blink = 0.0;
uniform float surge = 0.0;
uniform float flow = 0.0;
uniform float glint = 0.0;

vec3 eyelid(vec3 c, vec2 uv) {
	vec2 p = uv * vec2(1536.0,2048.0) - vec2(628.8,389.4);
	float x = p.x / 25.2;
	float y = p.y + 0.401 * p.x;
	float sq = x*x;
	float cover = clamp(4.07-4.0*sq,0.0,1.0) * clamp((y+10.3)*0.465,0.0,1.0);
	cover *= clamp((11.1-6.6*sq-y)*0.71,0.0,1.0) * clamp(blink*5.45,0.0,1.0);
	float dist = y - mix(-6.24,5.45-4.7*sq,blink);
	cover *= max(clamp(8.0*blink-6.9,0.0,1.0),clamp(1.31-0.49*dist,0.0,1.0));
	float lash = clamp(0.53+(1.91-1.5*sq-abs(dist))*0.88,0.0,1.0);
	vec3 skin = mix(paint(vec3(255,234,219)),paint(vec3(230,171,148)),clamp(1.1-0.12*abs(dist),0.0,1.0));
	return mix(c,mix(skin,paint(vec3(46,23,33)),lash),cover);
}

vec3 gild(vec3 c, int id, vec2 uv) {
	float crest = clamp(4.0*cos(uv.x*6.0+(1.0-uv.y)*23.0-flow*TAU)-3.0,0.0,1.0);
	bool metal = id == 12 || (id >= 14 && id <= 16);
	bool silk = id == 10 || id == 18 || id == 21 || id == 22;
	float spark = id < 9 ? 0.0 : (metal ? 0.44 : (silk ? 0.245 : 0.084));
	float light = id < 4 ? 0.044 : (id < 9 ? 0.0 : (metal ? 0.90 : (silk ? 0.54 : 0.17)));
	float k = clamp(crest*spark + surge*light,0.0,1.0);
	c *= mix(vec3(1.0),vec3(1.51,1.38,1.13),k);
	c = mix(c,paint(vec3(255,190,77)),0.065*k);
	return mix(c,paint(vec3(255,250,210)),0.42*glint);
}

void fragment() {
	// Both UV channels are attached to the skinned mesh. The first two
	// components encode a ramp, ambient bias, and local portrait opacity.
	float row = UV.x*32.0;
	int id = int(row);
	float bias = (fract(row)-0.5)/0.42;
	float key = dot(normalize(NORMAL),normalize(vec3(-0.61,0.78,0.64)));
	float sample_x = clamp((key+bias)*0.38 + 0.5,0.0,1.0);
	vec2 swatch = vec2(255.0 * sample_x + 0.5, floor(row)+0.5);
	vec3 c = texture(pigments,swatch / vec2(textureSize(pigments,0))).rgb;
	vec4 detail = texture(portrait,UV2);
	c = mix(c,detail.rgb,(1.0-UV.y)*detail.a);
	if (blink > 0.0 && (id == 1 || (id >= 4 && id <= 9))) c = eyelid(c,UV2);
	c = gild(c,id,UV2);
	if (dissolve > 0.0) {
		vec2 fault = vein(UV2);
		if (fault.x > 0.0) discard;
		c = amber(c,fault);
	}
	ALBEDO = c;
}
