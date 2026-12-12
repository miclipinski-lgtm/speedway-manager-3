shader_type spatial;
render_mode cull_disabled;
float hash(vec2 p) {
    vec3 q=fract(p.xyx*vec3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
void fragment() {
    float u=fract(UV.x);
    float h=UV.y;
    float edge=min(u,1.0-u);
    float weld=smoothstep(.002,.0035,edge)*(1.0-smoothstep(.0045,.007,edge));
    float seam=1.0-smoothstep(0.0,.021,edge);
    float stripe=smoothstep(.89,.898,h)*(1.0-smoothstep(.932,.94,h));
    float wrinkle=sin(42.0*u+7.0*h+sin(24.0*h))*exp(-abs(h-.12)*8.0);
    float mud=hash(floor(UV*vec2(60.0,28.0)));
    float grain=hash(floor(UV*vec2(220.0,92.0)));
    float dirt=(1.0-smoothstep(.01,.34+.14*mud,h))*(.4+.55*grain);
    vec3 fabric=mix(COLOR.rgb,vec3(.76,.72,.61),stripe*.72+weld*.32);
    ALBEDO=mix(fabric,vec3(.145,.096,.065),dirt)*(1.0-.52*seam+.065*wrinkle);
    ROUGHNESS=.48+.31*dirt;
    SPECULAR=.34;
}