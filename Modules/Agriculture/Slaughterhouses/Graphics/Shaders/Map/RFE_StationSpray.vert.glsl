#version 450
#include "RFE_StationSpray.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;

void main() {
    int i = int(inPosition.y);
    uv = vec2(.5+inPosition.x,.5-inPosition.z);
    if (i >= int(spray._Timing.z)) {
        gl_Position = vec4(2.,2.,2.,1.);
        return;
    }
    vec4 pair = i < 2 ? spray._Pair0 : i < 4 ? spray._Pair1 : i < 6 ? spray._Pair2 : spray._Pair3;
    vec2 target = i%2 == 0 ? pair.xy : pair.zw;
    float t = 1.-spray._Timing.x/spray._Timing.y;
    vec2 pos = target*mix(.48,1.,t)+inPosition.xz*(.35+.52*t);
    pos.y += .16*sin(3.14159265*t);
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos.x,0.,pos.y,1.);
}
