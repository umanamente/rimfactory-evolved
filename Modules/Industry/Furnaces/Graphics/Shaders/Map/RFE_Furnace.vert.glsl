#version 450
#include "RFE_Furnace.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) flat out vec4 motion;
layout(location=1) out vec2 vUv;

void main() {
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(inPosition,1.);
    vUv = vec2(inPosition.x,-inPosition.z)+.5;
    float firing = fx._Motion.y, cooling = fx._Motion.z;
    float kind = abs(fx._Stock.z);
    float heat = min(1.,firing/(kind > .5 ? 90. : 125.))*(1.-cooling/240.);
    float flame = kind > 1.5 ? 0. : min(1.,firing/85.)*max(0.,1.-cooling/68.);
    float drive = min(1.,firing/(kind > .5 ? 42. : 68.))*max(0.,1.-cooling/36.);
    motion = vec4(fx._Motion.x,heat,flame,drive);
}
