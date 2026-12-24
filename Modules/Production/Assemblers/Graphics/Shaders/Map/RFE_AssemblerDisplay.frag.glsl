#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    float _Mode;      // @default = 0.0
    float _Aspect;    // @default = 1.0
    float _Progress;  // @default = 0.0
    float _Sweep;     // @default = 1.0
} panel;
layout(set=2,binding=1) uniform sampler2D _MainTex;

vec4 signalColor(vec2 p)
{
    if (panel._Mode < 2.5) return texture(_MainTex, p);
    float t = panel._Sweep;
    float pulse = sin(3.14159265 * t);
    if (panel._Mode < 3.5)
    {
        // Only the second of the two gold output nodes pulses at completion.
        vec4 node = texture(_MainTex, p);
        float intensity = pulse * pulse * smoothstep(.70,.79,p.x) * smoothstep(.40,.54,p.y);
        node.rgb = mix(node.rgb, vec3(1.,.96,.64), intensity * .32);
        node.a = min(1., node.a * (1. + .6 * intensity));
        return node;
    }

    // The last crystal texture pairs the complete blue and gold facets.
    vec2 uv = vec2(p.x * .5, p.y);
    vec4 gold = texture(_MainTex, uv + vec2(.5, 0.));
    if (t >= 1.) return gold;
    float axis = (p.x - .155) / .69;
    float distanceToFront = axis - mix(-.28, 1.28, t);
    vec4 facet = mix(gold, texture(_MainTex, uv), smoothstep(-.12, .12, distanceToFront));
    float glint = (1. - smoothstep(0., .136, abs(distanceToFront))) * pulse * .69;
    facet.rgb = mix(facet.rgb, vec3(1., .995, .89), glint);
    facet.a = min(1., facet.a * (1. + .25 * glint));
    return facet;
}

void main()
{
    vec2 p = vUv * panel._MainTex_ST.zw + panel._MainTex_ST.xy;
    if (panel._Mode > 1.5)
    {
        outColor = signalColor(p);
        if (outColor.a < .004) discard;
        return;
    }

    vec2 dp = fwidth(p);
    float px = max(dp.x, dp.y);
    float aspect = panel._Aspect;
    vec2 delta = abs(p - .5) - vec2(.41, .405);
    float edge = length(max(delta, vec2(0))) + min(max(delta.x, delta.y), 0.) - .094;
    float mask = 1. - smoothstep(-px * .6, px * .6, edge);
    vec3 bg = mix(vec3(.092,.124,.142), vec3(.144,.184,.204), 1. - p.y);
    if (panel._Mode > .5)
    {
        vec2 uv = (p - vec2(.5,.526)) * vec2(aspect,1.) / min(aspect * 1.12, 1.105) + .5;
        vec4 catalog = texture(_MainTex, clamp(uv,0.,1.));
        outColor = vec4(mix(bg, catalog.rgb, catalog.a), mask);
        return;
    }

    // At distant zooms keep the product readable and omit subpixel bars.
    bool bar = px <= 1. / 16.;
    float span = min(aspect * .86, bar ? .72 : .88);
    if (px > 1. / 44.) span = min(aspect * .94, bar ? .80 : .96);
    vec2 uv = (p - vec2(.5, bar ? .444 : .5)) * vec2(aspect,1.) / span + .5;
    vec4 item = texture(_MainTex, clamp(uv,0.,1.));
    item.a *= float(all(lessThan(abs(uv - .5), vec2(.5))));
    float value = dot(item.rgb, vec3(.26,.64,.10));
    vec3 result = mix(bg, mix(vec3(value), item.rgb, .58), item.a);
    if (bar)
    {
        vec2 a = abs(p - vec2(.5,.863)) - vec2(.344, max(.019,dp.y));
        float zone = 1. - smoothstep(-.5,.5,max(a.x / dp.x, a.y / dp.y));
        float left = (p.x - .156 - panel._Progress * .688) / dp.x;
        vec3 tint = vec3(.74,.81,.80);
        result = mix(result, tint * mix(1.,.35,smoothstep(-.5,.5,left)), zone);
    }
    outColor = vec4(result, mask);
}
