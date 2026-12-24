#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
#include "RFE_PortCargo.glsl"
layout(location=0) out vec2 uv;
layout(location=1) flat out vec4 tint;
layout(location=2) flat out float cutoff;

void main() {
    // Standard materials need only the sprite bounds and the transfer tick.
    // The native-material fallback in PortMotion uses the same aperture.
    vec2 size = u._PortShape.xy;
    vec2 offset = u._PortShape.zw;
    bool chest = u._PortClip.w > .5;
    float frame = abs(u._PortSprite.w);
    float initial = min(1.,(chest ? .766 : .696)/(u._PortClip.x*size.x));
    float front = chest ? -.154 : -.278;
    float apex = chest ? .110 : .096;
    float start = min(chest ? -.385 : -.535,(chest ? -.171 : -.294)-initial*u._PortClip.z*size.y);
    float growth = smoothstep(10.,37.,frame);
    float scale = mix(initial,1.,growth);
    vec2 origin = vec2(mix(-u._PortClip.y*size.x*initial,offset.x,growth),
        mix(start,apex+offset.y,smoothstep(0.,24.,frame))-apex*smoothstep(24.,40.,frame));
    vec4 shape = vec4(origin,size*scale*vec2(.5,1.));
    float bottom = origin.y-shape.w*.5;
    float low = max(bottom,mix(front,min(-.508,bottom),smoothstep(chest ? 20. : 23.,31.,frame)));
    float high = origin.y+shape.w*.5;
    float z = mix(low,max(low,high),inPosition.z);
    float distanceToLip = clamp(chest ? (-.099-z)/.055 : (.06-z)/.338, 0., 1.);
    float arc = sqrt(max(0., 1.-distanceToLip*distanceToLip));
    float aperture = chest ? .383-.055*(1.-arc) : .348*arc;
    float side = 2.*inPosition.x-1.;
    float rim = clamp(side*aperture, shape.x-shape.z, shape.x+shape.z);
    float x = mix(rim, shape.x+side*shape.z, smoothstep(16.,24.,frame));

    vec2 tex = .5+(vec2(x,z)-shape.xy)/vec2(2.*shape.z,shape.w);
    if (u._PortSprite.y > .5) tex.x = 1.-tex.x;
    int turns = int(u._PortSprite.x);
    if ((turns & 1) != 0) tex = vec2(1.-tex.y,tex.x);
    if ((turns & 2) != 0) tex = 1.-tex;
    // Mesh uploads invert V in RimWorld. Procedural UVs need the same conversion.
    uv = vec2(tex.x,1.-tex.y);
    tint = u._PortTint;
    if (u._PortSprite.w < 0.) tint.a *= smoothstep(1.,10.,frame);
    cutoff = u._PortSprite.z;
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(x,0.,z,1.);
}
