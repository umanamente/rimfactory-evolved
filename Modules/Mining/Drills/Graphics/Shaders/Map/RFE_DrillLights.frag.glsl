#version 450
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(set=2, binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;
layout(set=2, binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec2 v;
layout(location=1) in vec2 atlasUV;
layout(location=2) in float intensity;
layout(location=0) out vec4 outColor;
void main(){
    // The light footprints have transparent gutters between them.
    if(dot(v,v)>=1. || atlasUV.y>=1. || u._GameTime<0.)discard;
    vec4 light=texture(_MainTex,atlasUV);
    if(light.a<.003)discard;
    outColor=vec4(light.rgb,light.a*intensity);
}
