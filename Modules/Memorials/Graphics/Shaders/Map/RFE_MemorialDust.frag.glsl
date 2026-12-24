#version 450
layout(location = 0) in vec2 offset;
layout(location = 1) in vec2 uv;
layout(location = 2) in vec4 light;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms {
    vec4 _Time;
} u;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;

void main() {
    float d2 = dot(offset, offset);
    if (u._Time.y < 0. || light.x < .008 || d2 > 256.) discard;

    // Motes on the far side of the spiral recede behind the sculpture's silhouette.
    float cover = texture(_MainTex, uv).a;
    float power = light.x * (light.w < 0. ? 1. - .85 * cover : 1.);
    vec3 gold = mix(vec3(1., .52, .15), vec3(1., .86, .45), light.z);
    float r2 = d2 / (light.y * light.y);
    float halo = .41 * exp(-r2 / 6.25) + .15 * exp(-r2 / 16.);
    float core = 1.6 * exp(-r2 / .5184);
    float intensity = halo + core;
    float alpha = min(1., power * intensity);
    if (alpha < .002) discard;
    outColor = vec4(mix(gold, vec3(1., .975, .78), core / intensity), alpha);
}
