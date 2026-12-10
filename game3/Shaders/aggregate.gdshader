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
    float patches=noise2(ground*.24);
    vec2 grainUV=UV*vec2(1.34,1.13);
    vec3 scan=texture(aggregate_albedo,grainUV).rgb;
    float luminance=dot(scan,vec3(.299,.587,.114));
    float phase=UV.y*31.0+noise2(ground*.19)*3.8;
    // Fade unresolved furrows toward their average coverage at grazing angles.
    float resolved=1.0-smoothstep(1.0,3.14159,fwidth(phase));
    float grooves=mix(.24,smoothstep(.47,.95,sin(phase)),resolved);
    vec3 earth=mix(vec3(.26,.18,.14),vec3(.49,.35,.25),loose*.72+patches*.24);
    vec3 cinders=mix(vec3(luminance),scan,.38)*earth*2.8;
    ALBEDO=max(vec3(.01),cinders*(1.08-.32*packed-.27*wet)*(1.0-grooves*.17*packed));
    ROUGHNESS=clamp(mix(.78,.96,texture(aggregate_roughness,grainUV).r)-wet*packed*.36+.05*loose,.36,.99);
    SPECULAR=.22+.26*packed*wet;
    NORMAL_MAP=texture(aggregate_normal,grainUV).rgb;
    float polished=wet*packed;
    NORMAL_MAP_DEPTH=mix(.38,.94,loose)*(1.0-.48*polished);
    AO=mix(.89,1.0,patches);
}
