#version 450
#include "RFE_PortMist.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out float strength;

void main() {
    vec4 phase = u._MistPhase;
    uv = vec2(.5+inPosition.x,.5-inPosition.z);
    if (phase.w > .5) {
        gl_Position = camera.ViewProj*push.modelMatrix*vec4(inPosition,1.);
        if (phase.w > 1.5) {
            strength = mix(phase.y,1.,smoothstep(0.,1.,phase.x));
        } else {
            // One tile every three ticks, staggered by the chest's map cell.
            ivec2 cell = ivec2(push.modelMatrix[3].xz);
            int frame = (int(phase.x)/3+cell.x*37+cell.y*61)%160;
            uv = (vec2(frame%16,frame/16)+uv)/vec2(16.,10.);
            strength = phase.z*(phase.y < 0. ? 1.-smoothstep(0.,12.,-phase.y-1.) : smoothstep(40.,76.,phase.y));
        }
        return;
    }
    int i = int(inPosition.y);
    float t = (phase.x-float(i)*5.-3.*phase.z)/36.;
    strength = phase.y*smoothstep(0.,1.,t*4.6)*smoothstep(0.,1.,(1.-t)*1.93);
    if (strength <= 0.) {
        gl_Position = vec4(2.,2.,2.,1.);
        return;
    }
    float seed = u._MistPhase.z;
    float side = (i & 1)==0 ? -1. : 1.;
    float x = side*(.13+.59*t+.038*sin(9.*t+2.*float(i)+6.*seed));
    float z = -.15+.101*sin(5.*t+1.25*float(i))-.22*t*t+.048*seed;
    vec2 local = inPosition.xz*vec2(.38+.52*t,.16+.43*t);
    float angle = radians(side*(-20.+46.*t));
    float c = cos(angle), s = sin(angle);
    vec2 pos = vec2(x,z) + mat2(c,-s,s,c)*local;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos.x,0.,pos.y,1.);
}
