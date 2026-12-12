shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform vec3 home : source_color;
uniform vec3 trim : source_color;
varying vec3 tint;
void vertex() {
    float part = UV.x;
    vec4 seed = INSTANCE_CUSTOM;
    float phase = TIME*(2.1+seed.r*2.7)+seed.g*48.0;
    float sway = sin(phase*0.68)*0.024+sin(phase*0.22)*0.036;
    float bounce = smoothstep(0.6,1.3,VERTEX.y);
    VERTEX.x += sway * bounce;
    VERTEX.y += (0.023*sin(phase)+0.085*UV.y*sin(phase*1.35))*bounce;
    tint=COLOR.rgb;
    if (part > 4.5) {
        tint = mod(floor(VERTEX.x*6.0),2.0) < 1.0 ? trim : home;
    } else if (part > 3.5) {
        tint = mix(vec3(0.012,0.019,0.025),vec3(0.045,0.065,0.103),seed.r);
    } else if (part > 2.5) {
        tint = seed.g < 0.21 ? home : mix(vec3(0.016,0.009,0.006),vec3(0.28,0.17,0.089),seed.r*seed.r);
    } else if (part > 1.5) {
        tint = mix(vec3(0.19,0.077,0.037),vec3(0.75,0.47,0.29),seed.b);
    } else if (part > 0.5 && seed.a<0.24 && VERTEX.y>0.81) {
        tint=mix(tint,trim,.55);
    }
    tint *= mix(0.32,0.94,smoothstep(.03,1.51,VERTEX.y));
}
void fragment() {
    ALBEDO=tint;
    ROUGHNESS=.96;
}