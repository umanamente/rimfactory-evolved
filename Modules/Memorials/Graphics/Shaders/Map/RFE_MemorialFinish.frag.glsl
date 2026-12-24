#version 450

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms {
    vec4 _Color;      // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _MainTex_ST; // @default = vec4(0.0, 0.0, 1.0, 1.0)
    vec4 _ColorTwo;   // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    float _Design;
} u;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _MaskTex;

const vec3 ivory = vec3(.96, .923, .82);
const vec3 slate = vec3(.31, .36, .41);
const vec3 brass = vec3(1., .785, .393);
const vec3 jade = vec3(.44, .70, .625);
const vec3 steel = vec3(.58, .715, .828);
const vec3 copper = vec3(.82, .525, .336);

float oval(vec2 p, vec2 center, vec2 radii) {
    return 1. - smoothstep(.94, 1.03, length((p - center) / radii));
}

// Local coordinates follow the five original 256 px drawings, including their margins.
// Only masked areas take pigment, so the ink outlines and shading survive at every zoom.
vec3 pigment(int design, vec2 p) {
    const float widths[5] = float[5](90., 84., 69., 78., 92.);
    const float tops[5] = float[5](205., 205., 198., 204., 205.);
    if (p.y >= tops[design - 1]) {
        float dx = (p.x - 128.) / widths[design - 1];
        return abs(p.y - 218. + 9. * dx * dx) < 1.9 ? brass : slate;
    }
    if (design == 1) { // Shared plan
        bool paper = p.y >= 135. && p.x >= 65. + (180. - p.y) * .35 &&
                     p.x <= 201. - (181. - p.y) * .4;
        return mix(paper ? ivory : jade, brass, oval(p, vec2(174, 170), vec2(13, 11)));
    }
    if (design == 2) { // Printer
        if (p.y > 180. && p.x > 88. && p.x < 171.) return slate;
        float spool = p.y <= 83. && p.x <= 102. ? 1. : oval(p, vec2(101, 60), vec2(34, 33));
        float head = oval(p, vec2(141, 135), vec2(14, 23));
        return mix(steel, brass, max(spool, head));
    }
    if (design == 3) { // Pegasus
        float t = (p.y - 81.) / 9.;
        float mane = 139. + .11 * (p.y - 53.) - 8. * exp(-t * t);
        if ((p.x > mane && p.y < 90.) || (p.x > 159. && p.y > 86. && p.y < 150.) ||
            (p.y < 39. && p.x > 116. && p.x < 143.)) return brass;
        return mix(ivory, brass, oval(p, vec2(147, 106), vec2(26, 17)));
    }
    if (design == 4) { // Infinity belt
        return p.x >= 66. && p.x <= 91. && p.y >= 159. && p.y <= 186. ? brass : jade;
    }
    // Handover
    if (p.y > 129. && p.y < 179. && p.x > 99. && p.x < 164.) return ivory;
    float joint = max(oval(p, vec2(52, 118), vec2(8, 9)), oval(p, vec2(188, 109), vec2(7)));
    joint = max(joint, oval(p, vec2(210, 139), vec2(7)));
    return mix(p.x < 103. ? copper : steel, brass, joint);
}

void main() {
    vec2 uv = vUv * u._MainTex_ST.zw + u._MainTex_ST.xy;
    vec4 art = texture(_MainTex, uv);
    float weight = texture(_MaskTex, uv).r;
    if (art.a < .5) discard;
    vec3 finish = pigment(clamp(int(round(u._Design)), 1, 5), uv * 256.);
    outColor = vec4(art.rgb * mix(vec3(1.), finish, weight), art.a) * vColor;
}
