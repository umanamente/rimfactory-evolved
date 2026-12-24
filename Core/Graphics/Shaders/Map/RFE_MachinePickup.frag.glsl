#version 450
#include "RFE_MachinePickup.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec2 local;
layout(location=1) flat in vec3 motion;
layout(location=0) out vec4 outColor;

void main() {
    float t = motion.z;
    float angle = u._DropSize.z * 1.57079633;
    float c = cos(angle), s = sin(angle);
    vec2 p = local * vec2(sign(u._DropSize.x),1.);
    vec2 uv = mat2(c,s,-s,c)*p;
    vec4 cargo = texture(_MainTex,vec2(.5+uv.x,.5-uv.y))*u._DropTint;
    // Reveal the rising item behind the front rim, then let it clear the tray.
    float rim = smoothstep(-.16,-.13,motion.y + local.y*u._DropSize.y);
    cargo.a *= mix(rim,1.,smoothstep(.1,.26,t))*smoothstep(0.,.12,t)*(1.-smoothstep(.76,1.,t));
    outColor = cargo;
}
