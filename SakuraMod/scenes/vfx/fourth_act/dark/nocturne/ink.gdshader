shader_type spatial;
render_mode unshaded, cull_front, fog_disabled;
#include "night.gdshaderinc"

void vertex() {
    VERTEX += NORMAL * (COLOR.a*.015);
}

void fragment() {
    int id = int(UV.x*32.);
    float night = distance_to_night(UV2);
    if (night < -.111 || (id>=24 && id<=30) || id==16 || id==17 || id==19 || id==20) discard;
    vec3 c = paint(vec3(12.,8.,28.));
    if (id==0 || id==1) c = paint(vec3(82.,45.,70.));
    if (id==2 || id==18) c = paint(vec3(84.,46.,75.));
    if ((id>=3 && id<=5) || id==23) c = paint(vec3(10.,6.,28.));
    if (id==9 || id==11) c = paint(vec3(33.,25.,53.));
    if (id==10 || id==31 || (id>=13 && id<=15)) c = paint(vec3(18.,13.,45.));
    if (id==12) c = paint(vec3(40.,17.,71.));
    ALBEDO = light_edge(c,night,.021);
}
