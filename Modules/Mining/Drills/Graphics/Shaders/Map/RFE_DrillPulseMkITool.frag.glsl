#version 450
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(set=2, binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(set=2, binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec4 uv;
layout(location=1) in vec3 shade;
layout(location=0) out vec4 outColor;
void main(){
    vec4 metal=texture(_MainTex,uv.xy);
    float aperture=texture(_MainTex,uv.zw).a;
    float alpha=metal.a*aperture;
    if(u._GameTime<0. || uv.y>=343./608. || alpha<.08)discard;
    // Ambient occlusion and the warm reflection stay anchored to the bore.
    float nearGuide=smoothstep(844.,866.,shade.y+.0049*shade.x*shade.x);
    float depth=smoothstep(950.,1042.,shade.y);
    vec3 steel=metal.rgb*mix(.46,1.,nearGuide)*(1.-.4*depth);
    steel+=shade.z*vec3(.74,.23,.045)*smoothstep(877.,1034.,shade.y);
    outColor=vec4(steel,alpha);
}
