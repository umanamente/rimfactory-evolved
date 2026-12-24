#version 450
layout(location=0) flat in vec4 motion;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

#include "RFE_Grinder.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;

// Use the source artwork's top-left coordinates throughout. Explicit gradients
// keep the mip level stable across the edges of adjacent pieces.
vec4 sprite(vec2 p, float pixel)
{
    return textureGrad(_MainTex, p / 1254., vec2(pixel / 1254.,0.), vec2(0.,pixel / 1254.));
}

vec3 over(vec3 back, vec4 front)
{
    return mix(back, front.rgb, front.a);
}

vec3 chamber(vec2 p, float pixel)
{
    vec2 d = p - vec2(604.,458.);
    vec3 color = mix(vec3(1.,.60,.19), vec3(.26,.048,.079), smoothstep(0.,410.,length(d)));
    vec2 cs = motion.xy;
    // The drive shafts meet on the normal to the feed direction.
    vec2 q = mat2(.9408,-.339,.339,.9408) * d;
    bool left = q.x < 0.;
    vec2 center = left ? vec2(443.,400.) : vec2(765.,516.);
    if (!left) cs = mat2(.73135,.682,-.682,.73135) * vec2(cs.x,-cs.y);
    vec2 rotor = mat2(cs.x,-cs.y,cs.y,cs.x) * (p - center);
    if (dot(rotor,rotor) < 183. * 183.)
        color = over(color, sprite(vec2(200.) + rotor, pixel));

    float feed = motion.z;
    if (q.y < 10.)
    {
        vec2 cut = q - vec2(24. - 40. * feed, mix(-430.,209.,feed));
        cut = mat2(.819,.574,-.574,.819) * cut;
        if (abs(cut.x) < 193. && abs(cut.y) < 154.)
            color = over(color, sprite(vec2(632.,192.) + cut, pixel));
    }
    else
    {
        // Three staggered rows fall from the preceding cut while the next enters.
        float t = fract(feed + .58);
        float column = clamp(round(q.x / (84. + 42. * t)), -1., 1.);
        float head = 780. * t - 37. - column * 18.;
        float row = round((head - q.y) / 100.);
        vec2 offset = q - vec2(column * (84. + 42. * t), head - row * 100.);
        if (row >= 0. && row <= 2. && dot(offset,offset) < 51. * 51.)
        {
            float spin = t * (column == 0. ? -3.4 : 3.1) + row + column;
            vec2 v = vec2(cos(spin),sin(spin));
            offset = mat2(v.x,-v.y,v.y,v.x) * offset * 2.8;
            color = over(color, sprite(vec2(980.,180.) + offset, 2.8 * pixel));
        }
    }
    return over(color, sprite(p + vec2(0.,200.), pixel));
}

void main()
{
    vec2 p = vUv * 1254.;
    float pixel = max(fwidth(p).x, fwidth(p).y);
    vec2 corner = max(abs(p - vec2(603.,462.)) - vec2(314.,216.), 0.);
    if (dot(corner,corner) < 900.)
        outColor = vec4(chamber(p, pixel), 1.);
    else if (p.y > 942. || (p.x > 1010. && p.y > 640. && p.y < 751.))
    {
        outColor = sprite(p, pixel);
        vec2 bar = (p - vec2(559.9,1019.)) / vec2(39.65,60.);
        if (bar.x >= 0. && bar.x < 8. * motor._Level && abs(bar.y - .5) < .5 && fract(bar.x) < .75)
            outColor.rgb = mix(vec3(.87,1.,1.), motor._Level >= 1. ? vec3(.15,.86,.54) : vec3(.18,.75,1.), bar.y);
    }
    else discard;
    outColor.a *= motion.w;
    if (outColor.a < .005) discard;
}
