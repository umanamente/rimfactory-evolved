#version 450
#include "RFE_Grinder.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) flat out vec4 motion;
layout(location=1) out vec2 vUv;

void main() {
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(inPosition,1.);
    vUv = vec2(inPosition.x,-inPosition.z)+.5;
    float age = motor._Motion.x, coast = motor._Motion.y;
    // Integral of the linear spin-up followed by a coast from the actual speed.
    float travel = age < 48. ? age*age/96. : age-24.;
    travel += min(1.,age/48.)*coast*(1.-coast/96.);
    float angle = mod(travel,72.)*(6.283185307/72.);
    float feed = mod(travel,105.)/105.;
    float light = min(1.,age/18.)*(1.-coast/48.);
    motion = vec4(cos(angle),sin(angle),feed,light);
}
