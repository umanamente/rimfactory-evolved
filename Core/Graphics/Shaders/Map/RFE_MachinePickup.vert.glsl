#version 450
#include "RFE_MachinePickup.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 local;
layout(location=1) flat out vec3 motion;

void main() {
    float age = (u._RFETransitTick.y-u._DropStart.y)*10000. + u._RFETransitTick.x-u._DropStart.x;
    float t = clamp(age*abs(u._DropSize.w),0.,1.);
    if (u._DropSize.w < 0.) t = 1.-t;
    float flight = smoothstep(.08,.95,t);
    float height = 4.*flight*(1.-flight);
    vec2 origin = u._DropStart.zw * (.72*flight);
    origin.y += .06 + .34*height - .22*(1.-smoothstep(0.,.24,t));
    float size = (.48 + .52*smoothstep(0.,.32,t)) * (1.-.64*smoothstep(.72,1.,t));
    local = inPosition.xz;
    motion = vec3(origin,t);
    vec2 p = origin + local * abs(u._DropSize.xy)*size;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(p.x,0.,p.y,1.);
}
