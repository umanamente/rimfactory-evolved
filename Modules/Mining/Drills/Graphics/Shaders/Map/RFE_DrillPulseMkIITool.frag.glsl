#version 450
layout(std430, set=2, binding=2) readonly buffer _DrillData { vec4 data[]; };
layout(set=2, binding=0) uniform MaterialUniforms {
    float _GameTime;
} u;

layout(set=2, binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec4 uv;
layout(location=1) in vec4 shade;
layout(location=0) out vec4 outColor;
void main(){
    vec4 metal=texture(_MainTex,uv.xy);
    float alpha=metal.a*texture(_MainTex,uv.zw).a;
    if(u._GameTime<0. || uv.y>=633./1152. || alpha<.10)discard;
    float guide=smoothstep(606.,628.,shade.y+.0037*shade.x*shade.x);
    float depth=smoothstep(914.,1020.,shade.y);
    vec3 steel=metal.rgb*mix(.40,1.,guide)*(1.-.46*depth);
    // Only the two windings carry a strong violet tint in the SVG.
    float band=smoothstep(.074,.15,metal.b-metal.g);
    float radius=abs(shade.x)/108.;
    float at=uv.y*1152.+radius*radius*32.;
    float soft=1.-smoothstep(8.,49.,min(abs(at-332.),abs(at-458.)));
    steel+=shade.z*guide*(band*vec3(.56,.25,.93)+soft*vec3(.17,.034,.26));
    steel+=shade.w*vec3(.47,.16,.78)*smoothstep(809.,1011.,shade.y);
    outColor=vec4(steel,alpha);
}
