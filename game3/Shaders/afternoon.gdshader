shader_type sky;
uniform sampler2D reflection_map : filter_linear, repeat_enable;
uniform float overcast = 0.0;

float rand2(vec2 p) {
    vec3 h = fract(p.xyx * vec3(.1031, .1030, .0973));
    h += dot(h,h.yzx + 33.33);
    return fract((h.x+h.y)*h.z);
}
float cloud(vec2 p) {
    vec2 c = floor(p), d = fract(p);
    d = d*d*(3.0-2.0*d);
    return mix(mix(rand2(c),rand2(c+vec2(1,0)),d.x),
               mix(rand2(c+vec2(0,1)),rand2(c+1.0),d.x),d.y);
}
float vapor(vec2 p) {
    float sum = 0.0;
    float w = .52;
    for (int i=0; i<6; i++) {
        sum += cloud(p)*w;
        p = mat2(vec2(1.63,-1.23),vec2(1.23,1.63))*p + vec2(5.47,13.2);
        w *= .51;
    }
    return sum;
}
void sky() {
    vec3 dir = EYEDIR;
    float h = max(0.0,dir.y);
    vec3 sun = normalize(vec3(-.756,.454,.472));
    float light = clamp(dot(dir,sun),0.,1.);
    vec3 skyBlue = mix(vec3(1.03,.82,.59),vec3(.24,.53,.88),smoothstep(.0,.23,h));
    skyBlue = mix(skyBlue,vec3(.048,.205,.48),smoothstep(.18,.67,h));
    vec2 p = vec2(1.67,2.4)*dir.xz / (h+.055);
    float density = vapor(p);
    float cover = smoothstep(.49-.22*overcast,.66-.16*overcast,density);
    vec3 clouds = mix(vec3(.96,.84,.73),vec3(.35,.47,.68),smoothstep(.54,.75,density));
    vec3 color = mix(skyBlue,clouds,cover*smoothstep(.03,.20,h));
    color += vec3(1.,.72,.38)*(.45*pow(light,9.)+2.3*pow(light,85.)+14.*smoothstep(.99984,.99995,light));
    color = mix(color,vec3(dot(color,vec3(.3,.55,.15)))*vec3(.73,.83,.97),overcast*.74);
    if (AT_CUBEMAP_PASS) {
        // Keep the stadium's HDR reflections in polished metal and goggles.
        color = mix(texture(reflection_map,SKY_COORDS).rgb,color,.19*smoothstep(-.05,.26,h));
    }
    COLOR = color;
}
