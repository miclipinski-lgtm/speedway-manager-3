shader_type spatial;
render_mode cull_disabled;
uniform sampler2D aggregate_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D aggregate_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D aggregate_roughness : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D live_soil : filter_linear, repeat_disable;
uniform bool live_enabled = false;
uniform float circuit_length = 360.0;
varying vec2 ground;
void vertex() { ground = (MODEL_MATRIX * vec4(VERTEX,1.0)).xz; }
float hash21(vec2 p) { return fract(sin(dot(p,vec2(41.3,127.1)))*43758.5453); }
float noise2(vec2 p) {
    vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
    return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),mix(hash21(i+vec2(0,1)),hash21(i+vec2(1)),f.x),f.y);
}
void fragment() {
    vec4 soil=COLOR;
    if(live_enabled) {
        vec2 dims=vec2(textureSize(live_soil,0));
        vec2 sample_at=vec2((fract(UV.x/circuit_length)*(dims.x-1.0)+.5)/dims.x,
                            (clamp(UV2.y,0.0,1.0)*(dims.y-1.0)+.5)/dims.y);
        soil=texture(live_soil,sample_at);
    }
    float wet=smoothstep(.24,.64,soil.r);
    float loose=smoothstep(.07,.42,soil.g);
    float packed=smoothstep(.42,.91,soil.b);
    float lane=UV2.y;
    float wave=noise2(ground*.11)-.5;
    float patches=noise2(ground*.37)+.35*wave;
    vec2 grainUV=UV*vec2(.73,.81);
    vec3 scan=texture(aggregate_albedo,grainUV).rgb;
    float luminance=dot(scan,vec3(.299,.587,.114));
    // The subsoil varies slowly around the oval. Tyres cut slender, overlapping
    // arcs into a much wider compacted line and push shale towards the fence.
    float line=lane+.038*wave+.046*sin(6.283185*UV.x/circuit_length*4.);
    float racing=exp(-pow(abs(line-.28)*5.,2.))+.57*exp(-pow(abs(line-.65)*8.,2.));
    float lip=smoothstep(.72,.97,line);
    float swath=UV.y+wave*.31+sin(ground.x*.15+ground.y*.21)*.17;
    float streak=noise2(vec2(UV.x*.18,swath*7.5));
    float scoring=noise2(vec2(UV.x*.53,swath*28.));
    float fade=1.-smoothstep(.016,.09,fwidth(swath));
    float wheelMarks=smoothstep(.52,.92,streak)*(.27+.6*racing);
    float polished=clamp(.65*wet*packed+.33*racing+.38*wheelMarks,0.,1.);
    float grain=texture(aggregate_albedo,ground*.18).r;
    vec3 clay=mix(vec3(.135,.076,.044),vec3(.31,.196,.118),clamp(.28*patches+.85*loose+lip*.45,0.,1.));
    vec3 soilColor=mix(clay,vec3(.081,.058,.043),.43*polished+.33*wheelMarks);
    ALBEDO=soilColor*clamp(.37+luminance*2.35+grain*.69,.42,1.9)
        *(.92+.26*patches+.33*(scoring-.5)*fade-.18*racing-.08*wet);
    ROUGHNESS=clamp(.66+.26*texture(aggregate_roughness,grainUV).r-.54*polished*wet+.08*loose,.32,.99);
    SPECULAR=.27+.17*polished;
    NORMAL_MAP=texture(aggregate_normal,grainUV).rgb;
    NORMAL_MAP_DEPTH=mix(.57,1.08,loose)*(1.-.52*polished);
    AO=mix(.83,1.,patches);
}
