#version 450
// Waylith discovers material bindings in the fragment stage.
layout(std430, set = 2, binding = 2) readonly buffer _DrillLightData
{
    vec4 data[];
};
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Color; // @color
    float _GameTime;
} u;
layout(location=0) in vec4 light;
layout(location=0) out vec4 outColor;
void main(){
    vec4 sun=u._Color*(1.-light.a);
    vec4 sum=light+sun;
    float limit=1.5-.5*min(sun.r,sun.b);
    float high=max(max(sum.r,sum.g),sum.b);
    outColor=sum*(.5*limit/max(limit,high));
}
