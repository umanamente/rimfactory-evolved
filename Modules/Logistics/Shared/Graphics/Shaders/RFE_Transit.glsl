// Shared by belt surfaces, loads, tables and articulated arms.
struct TransitInstance {
    vec4 origin; // cell centre xz, altitude, mode
    vec4 path;   // in and out tangents, or start angle and turn (quarter turns)
    vec4 next;   // next exit tangent and two wall aperture codes
    vec4 motion; // start tick, starting progress, rate, epoch
    vec4 glide;  // belt cargo only, see cargoTravel
    vec4 shape;  // sprite size, rotation, loaded flag or belt tier, status, phase, slit
    vec4 tint;
};
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
#include "RFE_TransitPath.glsl"

TransitInstance instanceData() {
    int k = 7 * gl_InstanceIndex;
    return TransitInstance(info[k],info[k+1],info[k+2],info[k+3],info[k+4],info[k+5],info[k+6]);
}
