shader_type spatial;
varying vec3 p;
void vertex(){p=VERTEX;}
float hash(vec2 q){return fract(sin(dot(q,vec2(127.1,311.7)))*43758.5453);}
void fragment(){float g=hash(floor(p.xz*24.0));float stripe=.5+.5*sin(p.z*.21);ALBEDO=mix(vec3(.055,.085,.055),vec3(.12,.17,.085),stripe*.3+g*.45);ROUGHNESS=.99;}
