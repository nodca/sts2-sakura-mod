shader_type spatial;
render_mode unshaded, fog_disabled;
#include "res://SakuraMod/scenes/vfx/fourth_act/fire_light/aurora/dawn.gdshaderinc"

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D pigments : source_color, filter_linear, repeat_disable;
uniform float brushwork = 1.0;
uniform float blink = 0.0;
uniform float gleam = 0.0;
uniform float sweep = 0.0;
uniform float crossing = 1.;

vec3 lashes(vec3 colour, vec2 p) {
    vec2 d = p - vec2(702.,385.9);
    float x = d.x / 22.4;
    float y = d.y + d.x * .298;
    float sq = x*x;
    float mask = clamp(5.06-5.1*sq,0.0,1.0);
    mask *= clamp(.68*y+8.13,0.,1.);
    mask *= clamp(11.87-6.*sq-y,0.,1.) * clamp(blink*6.,0.,1.);
    float dist = y - mix(-6.5,7.3-5.2*sq,blink);
    mask *= max(clamp(blink*9.3-7.9,0.,1.),clamp(1.46-.58*dist,0.,1.));
    float width = 1.94-1.65*sq;
    float line = clamp((width-abs(dist))*.962+.54,0.,1.);
    vec3 skin = mix(paint(vec3(255.,247.,233.)),paint(vec3(237.,194.,184.)),clamp(1.1-.129*abs(dist),0.,1.));
    return mix(colour,mix(skin,paint(vec3(88.,20.,42.)),line),mask);
}

void fragment() {
    float dawn = distance_to_dawn(UV2);
    if (dawn < -.111) discard;
    float row = UV.x*32.0;
    int id = int(row);
    float bias = (fract(row)-.50)/.42;
    float light = dot(normalize(NORMAL),normalize(vec3(-.54,.84,.63)));
    float x = clamp((light+bias)*.38+.5,0.,1.);
    vec2 swatch = vec2(255.0*x+.5,floor(row)+.5);
    vec3 c = texture(pigments,swatch/vec2(textureSize(pigments,0))).rgb;
    vec4 detail = texture(portrait,UV2);
    c = mix(c,detail.rgb,(1.-UV.y)*detail.a*brushwork);
    if (id==6) {
        vec2 p=UV2*vec2(1536.,2048.);
        float d=min(abs(p.y+.92*p.x-1543.)/73.,abs(p.y-1.8*p.x+209.)/97.);
        float shade=clamp(1.17-d,0.,1.)*clamp((1095.-p.y)/112.,0.,1.)*clamp((p.y-790.)/89.,0.,1.);
        c=mix(c,c*paint(vec3(185.,118.,121.)),crossing*shade*.58);
    }
    if (blink>0. && (id==1 || (id>=26 && id<=30))) {
        vec2 p = UV2 * vec2(1536.,2048.);
        c = lashes(c,p);
    }
    bool gold = id>=9 && id<=13;
    bool gems = id==14 || id==15;
    bool satin = id>=3 && id<=8;
    float glint = gems ? .82 : (gold ? .48 : (satin ? .075 : 0.0));
    float band = clamp(1. - 8.7*abs(UV2.x+.74*(1.-UV2.y)-2.2*sweep+.24),0.,1.);
    c = mix(c,paint(vec3(255.,253.,211.)),glint*gleam*(.056+.74*band));
    bool reflective = id==3 || id==4 || id==5 || id==9 || id==10 || id==11 || id==13;
    float day_weight = gems ? .21 : (reflective ? .115 : ((id<3 || (id>=26 && id<=30)) ? .013 : .056));
    ALBEDO = light_edge(c,dawn,day_weight);
}
