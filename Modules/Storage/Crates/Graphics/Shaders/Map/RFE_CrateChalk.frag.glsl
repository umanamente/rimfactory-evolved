#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _Counts;     // @default = vec4(0.0,8.0,1.0,1.0)
    vec4 _Lid;        // @default = vec4(0.00319,0.00687,0.0,0.0)
    vec4 _Plane;      // @default = vec4(0.0,0.0,180.0,80.0)
    vec4 _Numbers;    // @default = vec4(41.0,2.5,60.84,52.0)
    vec4 _Marks;      // @default = vec4(-49.0,-14.0,0.0,0.0)
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _SteelTex;

int glyphAt(int column) {
    int split = int(u._Counts.z);
    if (column == split) return 10;
    int value = int(column < split ? u._Counts.x : u._Counts.y);
    int place = column < split ? split - 1 - column : split + int(u._Counts.w) - column;
    for (int i=0; i<place; i++) value /= 10;
    return value % 10;
}

// Mirror only the contact pattern, never the handwriting.
vec3 relief(vec2 point) {
    vec2 surface = point * u._Lid.xy;
    float large = u._Lid.z;
    vec2 pos = surface * vec2(313.6,145.6 * (1.+large));
    float grain = fract(52.982 * fract(dot(floor(pos*2.8),vec2(.06711,.00584)))) - .5;
    float raised, contact;
    if (u._Lid.w > .5) {
        float textureValue = textureLod(_SteelTex,surface+.5,0.).r;
        raised = (textureValue - .86)*.59;
        contact = clamp(.98+raised+.21*grain,.53,1.);
    } else if (abs(pos.y) < 31.5) {
        // The bottom half of the chalk atlas holds aligned height and coverage masks.
        vec2 mask = (pos*2. + vec2(256.,320.+large*128.)) / vec2(1024.,512.);
        raised = textureLod(_MainTex,mask,0.).a - .32;
        contact = textureLod(_MainTex,mask+vec2(.5,0.),0.).a;
    } else {
        // Extend the diagonal brace above the central 64 units covered by the atlas.
        float h = 1. + large;
        float edge = 11.5*h - abs(pos.y + (16.65 - .435*pos.x)*h);
        raised = .48*smoothstep(-.5,3.5,edge) + .1*grain;
        contact = clamp(.94 + .25*grain - .53*(1.-smoothstep(0.,2.,abs(edge))),.0,1.);
    }
    return vec3(raised,contact,grain);
}

float stroke(vec2 p, vec2 a, vec2 b, float radius, float blur) {
    vec2 ab = b-a;
    float d = length(p-a-ab*clamp(dot(p-a,ab)/dot(ab,ab),0.,1.));
    return 1.-smoothstep(radius-blur,radius+blur,d);
}

// A slightly uneven loop and a single diagonal, centered on the usual count.
float slashedZero(vec2 p, float grain, float farView, float blur) {
    p = mat2(.991,.134,-.134,.991)*p / (1.+.11*u._Lid.z);
    float slash = stroke(p,vec2(-11.4,12.6),vec2(11.2,-12.9),1.65+.36*farView,blur);
    float dist = length(p*vec2(.98,1.04));
    if (abs(dist-10.75) > 3.5+blur) return slash;

    float t = atan(p.y,p.x);
    float radius = 10.75+.32*sin(3.*t+1.)+.13*cos(5.*t)-.28*sin(2.*t);
    float width = 1.78+.16*grain+.19*cos(2.*t+.6)+.15*sin(3.*t-1.1)+.36*farView;
    float loop = 1.-smoothstep(width-blur,width+blur,abs(dist-radius));
    return max(loop,slash);
}

vec4 tallies(vec2 p, float large, float farView, float blur) {
    // Undo the twelve-degree tilt. Only the nearest upright stroke can cover this pixel.
    p = mat2(.978148,.207912,-.207912,.978148)*p;
    float spacing = mix(12.8,13.25,large);
    float extent = mix(10.45,13.25,large);
    float radius = mix(1.99,2.35,farView)*(1.+.08*large);
    float index = clamp(floor(p.x/spacing+2.),0.,min(4.,u._Marks.z)-1.);
    vec2 q = p - vec2((index-1.5)*spacing,0.);
    float jitter = fract(index*.63+.19)-.5;
    float white = stroke(q,vec2(1.+jitter,-extent+jitter),vec2(-.9,extent+1.6*jitter),radius,blur);
    float red = 0.;
    if (u._Marks.z == 5.)
        red = stroke(p,vec2(-2.08*spacing,.95*extent),vec2(2.09*spacing,-.99*extent),radius*1.23,blur);
    float alpha = red + white*(1.-red);
    return vec4(mix(vec3(1.,.945,.835),vec3(1.,.53,.443),red/max(alpha,.001)),alpha);
}

void main() {
    vec2 uv = vUv * u._MainTex_ST.zw + u._MainTex_ST.xy;
    vec2 point = u._Plane.xy + (uv-.5)*u._Plane.zw;
    float count = u._Counts.z + 1. + u._Counts.w;
    vec2 strip = ((point-u._Numbers.xy)/u._Numbers.zw+.5)*vec2(count,1.);
    // Compute gradients before branching or wrapping between adjacent digits.
    vec2 delta = fwidth(strip);
    float farView = smoothstep(.024,.054,delta.y);
    float blur = max(.38,fwidth(point.y)*.62);
    bool emptyCrate = u._Counts.x == 0.;
    vec2 offset = point-(emptyCrate ? u._Numbers.xy : u._Marks.xy);
    bool marks = u._Marks.z > 0. && abs(offset.x) < 33. && abs(offset.y) < 24.;
    bool number = strip.x >= 0. && strip.x < count && abs(strip.y-.5) < .42;
    if (emptyCrate ? max(abs(offset.x),abs(offset.y)) > 21. : !marks && !number) discard;

    vec3 paper = relief(point);
    float raised = paper.x, contact = paper.y, grain = paper.z;
    float effect = .69 * (1.-.76*farView);
    if (emptyCrate || marks) {
        vec2 warp = effect*vec2(1.25*raised-.75*grain,-2.06*raised-.65*grain);
        if (emptyCrate)
            outColor = vec4(vec3(.6),slashedZero(offset+warp,grain,farView,blur));
        else
            outColor = tallies(offset+warp,u._Lid.z,farView,blur);
        outColor.a *= mix(1.,contact,effect);
        return;
    }

    int column = int(strip.x);
    int glyph = glyphAt(column);
    vec2 p = vec2(fract(strip.x),strip.y);
    p += effect * vec2((2.4*raised-1.4*grain)/22., (4.25*raised+grain)/56.);
    p.x = .5 + (p.x-.5)*.9;
    p.y += .009*sin(float(column)*4.2+float(glyph));
    // Keep the filter footprint out of the relief rows, including on a repeating sampler.
    if (abs(p.y-.5) > .39) discard;
    vec2 tex = (vec2(float(glyph),0.)+p)/vec2(16.,4.);
    vec2 footprint = min(delta,vec2(.15,.1))/vec2(16.,4.);
    vec2 dx = vec2(footprint.x,0.), dy = vec2(0.,footprint.y);
    float thin = textureGrad(_MainTex,tex,dx,dy).a;
    float bold = textureGrad(_MainTex,tex+vec2(0.,.25),dx,dy).a;
    float alpha = mix(thin,bold,farView)*mix(1.,contact,effect);
    outColor = vec4(1.,.945,.835,alpha);
}
