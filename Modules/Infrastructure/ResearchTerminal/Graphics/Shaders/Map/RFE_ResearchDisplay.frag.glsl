#version 450

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0, 0.0, 1.0, 1.0)
    float _GameTime;
} screen;

// Screen-space design units, measured from the upper left of the glass.
const vec3 cyan = vec3(.22, .96, .86);
const float samples[16] = float[16](
    255, 200, 227, 67, 140, 98, 268, 218,
    151, 55, 140, 260, 281, 130, 188, 309);

float reading(float index)
{
    int i = int(floor(index));
    return mix(samples[i & 15], samples[(i + 1) & 15], fract(index));
}

float segment(vec2 p, vec2 a, vec2 b)
{
    vec2 d = b - a;
    return length(p - a - d * clamp(dot(p - a, d) / max(dot(d, d), .001), 0., 1.));
}

float coverage(float distanceToEdge, float pixel)
{
    return 1. - smoothstep(-.6 * pixel, .6 * pixel, distanceToEdge);
}

void main()
{
    vec2 p = vec2(vUv.x, 1. - vUv.y) * vec2(1008., 356.);
    // Keep the trace readable when the inclined glass is foreshortened.
    // Measure stroke widths in the projected plane, not in stretched UVs.
    float pixel = fwidth(p.x);
    float tilt = pixel / max(fwidth(p.y), .0001);
    vec2 projection = vec2(1., tilt);
    bool running = vColor.r > .5;
    // One new reading every 27 game ticks. The game clock stops on pause.
    float time = running ? mod(screen._GameTime, 7.2) / .45 : 4.5;
    const float right = 676.;
    const float spacing = 112.;
    float alpha;
    vec3 color;
    if (p.x < 750.)
    {
        // Only the local segment and its two neighbours can cover this pixel.
        // Clip the newest segment at the stationary, interpolated read head.
        float index = time + (p.x - right) / spacing;
        int start = int(floor(index));
        float d = 1000.;
        float dots = 1000.;
        for (int i = start - 1; i <= start + 1; ++i)
        {
            if (float(i) > time) break;
            vec2 a = vec2(right + (float(i) - time) * spacing, samples[i & 15]);
            vec2 b = a + vec2(spacing, samples[(i + 1) & 15] - a.y) * min(time - float(i), 1.);
            d = min(d, segment(p * projection, a * projection, b * projection));
            int slot = i & 15;
            if (slot < 15 && slot % 3 == 0) dots = min(dots, length((p - a) * projection));
        }
        float head = length((p - vec2(right, reading(time))) * projection);
        float weight = sqrt(tilt);
        float trace = min(d - max(12. * weight, .48 * pixel), dots - 25. * weight);
        float light = coverage(head - 35. * weight, pixel);
        alpha = max(coverage(trace, pixel), light);
        alpha = max(alpha, .46 * (1. - smoothstep(10. * weight, 80. * weight, head)));
        alpha *= smoothstep(18., 148., p.x);
        color = mix(cyan, vec3(.75, 1., .96), light);
    }
    else
    {
        float row = clamp(round((p.y - 119.) / 62.), 0., 2.);
        float value = clamp((315. - reading(time - 2. * row)) / 264., 0., 1.);
        float width = 74. + 149. * value;
        vec2 halfSize = vec2(.5 * width, 16.);
        vec2 edge = (abs(p - vec2(759. + halfSize.x, 119. + row * 62.)) - halfSize) * projection;
        alpha = coverage(max(edge.x, edge.y), pixel);
        color = mix(vec3(.47,.92,.84), vec3(.28,.58,.54), .5 * row);
    }
    outColor = vec4(color, alpha * (running ? 1. : .47));
}
