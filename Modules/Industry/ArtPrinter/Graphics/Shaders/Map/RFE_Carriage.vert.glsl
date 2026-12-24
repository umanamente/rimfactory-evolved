#version 450
#include "RFE_Carriage.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 uv;
layout(location=1) flat out int part;

void main() {
    // The printer supplies the silhouette edges for the current scan line.
    vec4 state = printer._Motion;
    float sweep = .5-.5*cos(state.x*6.283185307);
    float park = smoothstep(.97,.995,state.z);
    float x = mix(150.+mix(printer._Edges.x,printer._Edges.y,sweep),78.,park);
    float y = mix(state.y,57.,park);
    float h = y/max(y,57.);
    bool running = printer._Edges.z > 0.;
    int layer = int(inPosition.y);
    uv = vec2(inPosition.x,-inPosition.z)+.5;
    vec4 box;
    if (layer == 0) {
        box = vec4(18.,max(y,57.)-50.,264.,31.);
        part = state.w < .5 ? 1 : 0;
    } else if (layer == 1) {
        box = vec4(x-39.,y-60.*h,78.,88.*h);
        part = !running || park > .1 ? 2 : state.w < .5 ? 3 : 4;
    } else {
        part = layer+3;
        if (state.w >= 1. || (layer == 3 && (!running || park >= .1))) {
            gl_Position = vec4(2.,2.,2.,1.);
            return;
        }
        box = layer == 2 ? vec4(-22.5,-22.5,345.,345.) : vec4(x-43.,y-31.,86.,62.);
    }
    vec2 pos = box.xy+uv*box.zw-150.;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(pos.x,.006*float(layer),-pos.y,1.);
}
