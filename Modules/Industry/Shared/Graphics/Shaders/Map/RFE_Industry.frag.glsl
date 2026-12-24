#version 450
layout(location=0) in vec2 sampleUv;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

#include "RFE_Industry.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;

void main()
{
    vec2 p = vUv;
    vec4 texel = texture(_MainTex, sampleUv);
    if (texel.a < .004) discard;
    float mode = data._Surface.w;
    if (mode < .5 || mode > 4.5)
        outColor = texel * data._Tint;
    else if (mode < 1.5)
    {
        // The artist's three channels are weights of stone, highlight, and white.
        vec3 rock = data._Tint.rgb * texel.r + data._Surface.rgb * texel.g + texel.b;
        outColor = vec4(rock, texel.a);
    }
    else if (mode < 2.5)
    {
        // A staggered pulse follows each of the seven opposing teeth.
        vec2 pos = p * vec2(256.,160.) + vec2(22.,28.);
        float wheel = clamp(round((pos.x - 53.) / 32.), 0., 6.);
        float row = 1. - 2. * mod(wheel, 2.);
        float angle = data._Surface.x * 6.283185307 - row * floor(wheel * .5) * .41 + (row < 0. ? .32 : 0.) + .59;
        float contact = .5 + .5 * cos(4. * angle);
        contact *= contact;
        vec2 distance = pos - vec2(53. + 32. * wheel, 107. - row * 9. * (1. - contact));
        float core = exp(-dot(distance * distance, vec2(.006, .026)));
        float haze = exp(-dot(distance * distance, vec2(.0019,.0032)));
        float amount = mix(.42, .16 + .84 * contact, data._Surface.y);
        vec3 light = data._Tint.rgb * (.56 * haze + .15) + sqrt(data._Tint.rgb) * core * .68;
        outColor = vec4(texel.rgb + light * amount * data._Tint.a * (1. - smoothstep(13., 38., abs(distance.y))), texel.a);
    }
    else if (mode < 3.5)
    {
        // Keep the cold chips grey and apply the selected light to hot sparks.
        vec3 spark = mix(data._Tint.rgb, vec3(1.), smoothstep(.88,1.,texel.r) * .45);
        outColor = vec4(texel.rgb * mix(vec3(1.), spark, smoothstep(.75,.91,texel.r)), texel.a);
    }
    else
    {
        float pixel = max(fwidth(p.x), .001);
        vec3 bar = mix(vec3(.65,.76,.69),vec3(.22,.29,.26),
                       smoothstep(-pixel*.5,pixel*.5,p.x-data._Surface.x));
        outColor = vec4(bar,1.);
    }
}
