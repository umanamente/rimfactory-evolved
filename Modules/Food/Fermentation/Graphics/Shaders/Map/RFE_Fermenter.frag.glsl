#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    // Batch fraction (-1 for empty), TankLamp, TankTap, power.
    vec4 _TankState;  // @default = vec4(-1.0,0.0,0.0,0.0)
    float _GameTime;
} tank;
layout(set=2,binding=1) uniform sampler2D _MainTex;

const float TAU = 6.28318531;

float cover(float d, float pixel)
{
    return 1. - smoothstep(-.55 * pixel, .55 * pixel, d);
}

float box(vec2 p, vec2 halfSize, float radius)
{
    vec2 d = abs(p) - halfSize + radius;
    return length(max(d,0.)) + min(max(d.x,d.y),0.) - radius;
}

// Positions in the circular hatch before perspective, radius and phase.
const vec4 bubbles[8] = vec4[8](
    vec4(-116,34,25,.13), vec4(-60,98,17,.73), vec4(31,-31,28,.47), vec4(92,60,20,.27),
    vec4(4,99,13,.61), vec4(-68,-56,12,.22), vec4(120,-38,14,.89), vec4(-22,44,11,.32));

vec3 liquid(vec2 p, float pixel, float level, bool working, bool powered)
{
    float light = 1. - smoothstep(.05,1.,length(p + vec2(46.,62.)) / 272.);
    vec3 wort = mix(vec3(.42,.13,.015), vec3(1.,.56,.07),light);
    vec3 beer = mix(vec3(.85,.32,.01), vec3(1.,.86,.22),light);
    vec3 color = mix(wort,beer,smoothstep(0.,1.,level));
    float t = tank._GameTime;
    float activity = 0.;
    if (working)
    {
        activity = .44 + .56 * sin(3.14159 * level);
        // At long range the liquid and lamps remain legible after bubbles disappear.
        if (pixel < 38.)
        {
            for (int i=0; i<8; i++)
            {
                vec4 b = bubbles[i];
                float phase = fract(t * (.75 + .25 * float(i % 3)) + b.w);
                vec2 delta = p - b.xy - vec2(10. * sin(TAU * (phase + b.w)),63. - 123. * phase);
                float radius = b.z * (.62 + .38 * activity) * (.46 + .65 * smoothstep(0.,.71,phase));
                float d = length(delta) - radius;
                float visibility = smoothstep(0.,.1,phase) * (1. - smoothstep(.8,1.,phase));
                float edge = cover(abs(d)-2.5,pixel);
                float shine = cover(length(delta + .34 * radius)-.27 * radius,pixel);
                color = mix(color,vec3(1.,.98,.77),visibility * max(edge,shine));
            }
        }
    }
    if (working || level >= 1.)
    {
        // A finished batch keeps a still head until the last product is delivered.
        float wave = working ? 9. * sin(3.14*t) + 7. * sin(.04*p.x + 4.7*t) : 0.;
        float edge = -119. + .00195*p.x*p.x + 10.*sin(p.x*.055) + 6.*cos(p.x*.092);
        float foam = min(p.y - edge - 31.*activity - wave, 288. - p.x - p.y - wave*.5);
        color = mix(color,vec3(1.,.94,.75),cover(foam,pixel));
    }
    float reflection = cover(abs(p.x + .85*p.y + 57.)-37.,pixel);
    color = mix(color,vec3(1.),.11*reflection);
    float r = length(p);
    float glint = cover(abs(r-159.)-9.,pixel) * smoothstep(55.,97.,-p.x) * smoothstep(18.,48.,-p.y);
    color = mix(color,vec3(1.,1.,.94),.85*glint);
    return powered ? color : color*.56 + vec3(.04,.04,.055);
}

vec4 hatch(vec2 p, float pixel, vec4 state)
{
    vec2 q = (p - vec2(566.,249.)) / vec2(.665,.54);
    float r = length(q);
    float width = pixel * 1.7;
    float inside = state.x < 0. ? 0. : cover(r - 191.,width);
    float rim = abs(r - 223.);
    float ring = state.w * (.27 * cover(rim-21.,width) + .73 * cover(rim-11.,width));
    vec3 c = mix(vec3(.36,.94,1.),vec3(.88,1.,1.),cover(rim-7.,width));
    if (inside > 0.)
    {
        vec3 fluid = liquid(q,width,state.x,state.y==2.,state.w>0.);
        c = mix(fluid,c,ring);
    }
    return vec4(c,inside + (1.-inside)*ring);
}

vec4 lamp(vec2 p, float pixel, float mode)
{
    if (mode == 0.) return vec4(0.);
    vec2 q = p - vec2(mode == 2. ? 549. : 655.,607.);
    vec3 c = mode == 2. ? vec3(.26,1.,.63) : mode == 3. ? vec3(1.,.18,.1) : vec3(1.,.73,.07);
    float alpha = .21*cover(length(q)-54.,pixel) + .79*cover(box(q,vec2(24.,32.),13.),pixel);
    if (mode == 1.) alpha *= .58 + .42*cos(3.14159*tank._GameTime);
    return vec4(mix(c,vec3(1.),.68*cover(box(q+vec2(9.,8.),vec2(4.,15.),4.),pixel)),alpha);
}

vec4 tap(vec2 p, float pixel, bool blocked)
{
    vec2 q = p - vec2(602.,758.);
    float ring = max(abs(length((q-vec2(0.,6.))*vec2(.91,1.))-66.)-10.,35.-abs(q.x));
    float handle = box(q+vec2(0.,32.),vec2(68.,18.),13.);
    float d = min(ring,handle);
    vec3 c = blocked ? vec3(1.,.2,.09) : vec3(.34,1.,.44);
    if (blocked && handle < 0. && fract((q.x + .55*q.y)/55.) < .42) c *= .23;
    return vec4(mix(vec3(.045),c,cover(d,pixel)),cover(d-7.,pixel));
}

void main()
{
    // Top-left origin on the brewer.svg canvas. The mesh covers just the display area.
    vec2 p = (vUv * tank._MainTex_ST.zw + tank._MainTex_ST.xy) * vec2(400.,832.) + vec2(366.,52.);
    vec2 footprint = fwidth(p);
    float pixel = max(footprint.x,footprint.y);
    vec4 state = tank._TankState;
    if (p.y < 430.) outColor = hatch(p,pixel,state);
    else if (p.y > 535. && p.y < 675.) outColor = lamp(p,pixel,state.y);
    else if (p.y >= 675. && state.z > 0.) outColor = tap(p,pixel,state.z == 2.);
    else discard;
    if (outColor.a < .005) discard;
    outColor *= texture(_MainTex,vUv);
}
