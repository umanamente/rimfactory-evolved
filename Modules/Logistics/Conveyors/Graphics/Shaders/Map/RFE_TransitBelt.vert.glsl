#version 450
layout(std430,set=2,binding=2) readonly buffer _Transit { vec4 info[]; };
layout(set=2,binding=0) uniform MaterialUniforms { vec4 _RFETransitTick; } clockData;
#include "RFE_Transit.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=0) out vec3 local;
layout(location=1) flat out float tier;
layout(location=2) flat out vec4 tint;

void main() {
    TransitInstance data = instanceData();
    tier = data.shape.x;
    tint = data.tint;
    bool slot = data.shape.w != 0.;
    float lip = slot ? 0. : inPosition.z;
    vec2 p = pathPoint(data.path.xy,data.path.zw,inPosition.x,inPosition.y);
    if (slot) p *= mix(vec2(.87,.21),vec2(.21,.87),abs(data.path.w));
    // Drop the near edge south in map space, independently of the belt direction.
    else p.y -= lip*.071;
    // XY time drives the load. All strips of one tier share the same visual phase.
    float phase = data.shape.y == 0. ? fract(clockData._RFETransitTick.z*(tier+1.)) : data.shape.z;
    local = vec3(inPosition.x-phase,inPosition.y,lip);
    p += data.origin.xy;
    gl_Position = camera.ViewProj*vec4(p.x,data.origin.z-.001*lip,p.y,1.);
}
