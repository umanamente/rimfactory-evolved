#version 450
#include "RFE_MagneticHopper.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(location=0) in vec2 local;
layout(location=1) flat in vec2 effect;
layout(location=0) out vec4 outColor;

void main() {
    if (effect.x == 4.) {
        outColor = texture(_MainTex,local)*u._PickupTint;
        return;
    }
    float light;
    bool field = u._FieldExit.w > 0.;
    if (field && effect.x == 0.) {
        // Match the flat intake strip and the two arcs in GrowzonePuller.cjs.
        float bar = length(vec2(local.x+42.,max(0.,abs(local.y)-34.)));
        vec2 q = local-vec2(3.,0.);
        float arc = smoothstep(-1.,3.,q.x)*(1.-smoothstep(33.,36.,q.x));
        float d = abs(length(q)-39.);
        light = max(1.-smoothstep(2.7,4.5,bar),
            arc*(.76*(1.-smoothstep(2.,3.6,d))+.24*(1.-smoothstep(2.,8.,d))));
    } else if (effect.x == 0.) {
        float radius = length(local);
        float d = abs(radius-43.);
        float arc = 1.-smoothstep(16.,19.,min(abs(local.x),abs(local.y)));
        float rim = arc*(.72*(1.-smoothstep(1.7,3.1,d))+.28*(1.-smoothstep(2.,8.,d)));
        float angle = .52+1.5707963*u._PickupShape.w;
        float c = cos(angle), s = sin(angle);
        vec2 pole = mat2(c,-s,s,c)*(local+vec2(0.,1.));
        float tip = length(vec2(abs(pole.x)-15.,pole.y+16.));
        light = max(rim,.75*(1.-smoothstep(3.,14.,tip)));
    } else {
        // A narrow curved front, fading at both tips. Positive X always points at the source.
        float d = abs(local.x+1.42*local.y*local.y);
        float aa = max(.01,.55*fwidth(d));
        float core = 1.-smoothstep(.052-aa,.052+aa,d);
        light = (.78*core+.24*(1.-smoothstep(.02,.20,d)))*(1.-smoothstep(.28,.49,abs(local.y)));
    }
    vec3 color = field ? mix(vec3(.35,.78,.32),vec3(.88,1.,.74),light)
                       : mix(vec3(.22,.81,.76),vec3(.66,1.,.91),light);
    outColor = vec4(color,light*effect.y*.90);
}
