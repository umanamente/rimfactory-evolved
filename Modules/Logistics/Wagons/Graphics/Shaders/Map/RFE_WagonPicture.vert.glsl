#version 450
// Covers the picture of a wagon at any angle, and the room above it for the tall parts.
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
#include "RFE_WagonPicture.glsl"
layout(location=0) out vec2 spot;
layout(location=1) flat out vec4 axes;
layout(location=2) flat out vec2 slice;

void main() {
    vec3 centre = push.modelMatrix[3].xyz;
    axes = vec4(push.modelMatrix[0].xz,push.modelMatrix[2].xz);
    slice = inUv0.xy;
    vec2 side = sign(inPosition.xz);
    spot = side*.5*(abs(axes.xy)+abs(axes.zw));
    if (side.y > 0.) spot.y += rise;
    spot += max(side*shadow,vec2(0.))*side;
    gl_Position = camera.ViewProj*vec4(centre.x+spot.x,centre.y,centre.z+spot.y,1.);
}
