#version 450
#include "RFE_Pusher.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out int part;

void main() {
    vec4 drive = piston._Drive;
    float stroke = .86*(smoothstep(0.,.38,drive.x)-smoothstep(.48,1.,drive.x));
    int layer = int(inPosition.y);
    part = layer == 0 ? int(drive.y) : layer+2;
    uv = vec2(inPosition.x,-inPosition.z)+.5;
    if (part == 0 || (part == 3 && stroke <= .01)) {
        gl_Position = vec4(2.,2.,2.,1.);
        return;
    }
    vec3 pos = vec3(inPosition.x,drive.w,inPosition.z);
    if (layer != 0 && stroke > .01) pos.y += drive.z;
    if (part == 3) pos.x = -.32+uv.x*stroke;
    if (part == 4) {
        pos.x += -.30+stroke;
        pos.y += drive.w;
    }
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos,1.);
}
