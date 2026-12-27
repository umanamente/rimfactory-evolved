#version 450
#include "RFE_WagonCharge.glsl"
layout(location=0) in vec2 ground;
layout(location=0) out vec4 outColor;

const float REACH = 1.7;
// The same as LongestGap in WagonGlow.
const float GAP = 6.;

float age(vec2 since) {
    return (u._RFETransitTick.y-since.y)*10000.+u._RFETransitTick.x-since.x;
}

float line(float d, float width, float aa) {
    return 1.-smoothstep(width-aa,width+aa,d);
}

// A bright head with a long tail, once per unit of x.
float comet(float x) {
    x = fract(x);
    return exp(-x*5.)*smoothstep(0.,.05,1.-x)+smoothstep(.95,1.,x);
}

void main() {
    float on = smoothstep(0.,30.,age(u._ChargeTimes.zw));
    if (u._ChargeGoal.z < .5) on = 1.-on;
    vec2 contact = mix(u._ChargeContact.xy,u._ChargeContact.zw,smoothstep(0.,27.,age(u._ChargeTimes.xy)));
    vec2 way = u._ChargeGoal.xy-contact;
    float far = max(length(way),.01);
    way /= far;
    vec2 q = ground-contact;
    float aa = max(fwidth(ground.x),.004);
    // Lines stay a pixel wide when the camera is far away.
    float thin = max(1.,aa/.022);
    // 91 whole pulses in the 10000 ticks of the clock, so that nothing jumps when it wraps.
    float time = u._RFETransitTick.x*.0091;
    float light = 0., white = 0., red = 0.;

    // The reach is the half of a square around the wagon. This is where the line to the wagon leaves it.
    bool cut = u._ChargeGoal.w > 0.;
    float cells = far*max(abs(way.x),abs(way.y));
    float end = cut ? min(far*u._ChargeGoal.w/max(cells,.01),far-.9) : far;
    // No power flows through a wire that is too short, so its light stands still.

    // The conduit on both sides of the contact. The pulses run towards it.
    const vec2 sides[4] = vec2[4](vec2(1.,0.),vec2(-1.,0.),vec2(0.,1.),vec2(0.,-1.));
    for (int i = 0; i < 4; i++) {
        float x = dot(q,sides[i]), y = dot(q,vec2(-sides[i].y,sides[i].x));
        float branch = u._ChargeBranches[i];
        if (branch <= 0. || x < 0. || x > branch+.08) continue;
        float fade = (1.-smoothstep(.25,REACH,x))*(1.-smoothstep(branch-.08,branch+.08,x));
        float pulse = cut ? .25 : comet(-(REACH-x)/3.6+time);
        light = max(light,line(abs(y),.042*thin,aa)*fade*(.34+.62*pulse));
        light = max(light,.22*exp(-y*y*55.)*fade*(.35+.65*pulse));
    }
    light = max(light,.55*exp(-dot(q,q)*38.));

    // From the contact on to the wagon.
    float s = dot(q,way), v = dot(q,vec2(-way.y,way.x));
    if (s > 0. && s < far) {
        float pulse = cut ? .45 : comet(-(REACH+s)/3.6+time);
        float core = line(abs(v),.02*thin,aa);
        float lit = max(core*(.24+.7*pulse),.17*exp(-v*v*90.)*pulse);
        white = cut ? 0. : pulse*core;
        if (cut) {
            // Red dashes for the cells that are missing. 95 whole breaths in the 10000 ticks of the clock.
            float breath = .78+.22*sin(u._RFETransitTick.x*.0095*6.2831853);
            float dash = smoothstep(0.,.08,abs(fract((s-end)/.62)-.5)-.18);
            float missing = max(line(abs(v),.042*thin,aa),.42*exp(-v*v*42.))*breath*dash;
            red = smoothstep(end-.02,end+.02,s);
            lit = mix(lit,missing,red);
            // The end of the reach.
            float knob = length(vec2(s-end,v));
            lit = max(lit,max(line(knob,.085*max(1.,aa/.05),aa),.4*exp(-knob*knob*30.)));
        }
        light = max(light,lit);
    }
    // The wire goes out when too much of it is missing.
    if (cut) light *= 1.-smoothstep(GAP-1.,GAP+.5,cells-u._ChargeGoal.w);
    vec3 color = mix(vec3(.36,.95,.88),vec3(.93,1.,.98),white*.75);
    outColor = vec4(mix(color,vec3(1.,.22,.15),red),clamp(light,0.,1.)*on);
}
