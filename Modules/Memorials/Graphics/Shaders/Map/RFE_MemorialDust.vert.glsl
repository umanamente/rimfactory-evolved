#version 450
layout(location = 0) in vec3 inPosition; // @vertex Position required
layout(location = 3) in vec4 inUv0; // @vertex TexCoord0 required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set = 0, binding = 0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(set = 2, binding = 0) uniform MaterialUniforms {
    vec4 _Time;
} u;
layout(location = 0) out vec2 offset;
layout(location = 1) out vec2 uv;
layout(location = 2) out vec4 light;

const float tau = 6.28318530718;

float randomValue(float n) {
    return fract(sin(n * 127.1 + 41.38) * 43758.545);
}

void main() {
    float design = floor(inUv0.z / 32.);
    float index = mod(inUv0.z, 32.);
    float seed = index + design * 29.;
    float a = randomValue(seed + 18.);
    float b = randomValue(seed + 5.);
    float h = randomValue(seed + 1.);

    // Stagger the twelve motes. Render time keeps the spiral slow even at high sim speeds
    // and lets it drift continuously while the colony is paused.
    float start = (index + .46 * (randomValue(seed + 30.) - .5)) / 12. + design * .173;
    float age = fract(u._Time.y / 16. + start);
    float phase = tau * (.55 * age + index * .382 + .13 * design);
    float depth = sin(phase);
    float width = design == 3. ? 68. : design == 4. ? 77. : 85.;
    vec2 center = vec2(128. + (width + 6. + 14. * a) * cos(phase),
                       211. - (138. + 39. * b) * age + 4. * depth);
    float fade = smoothstep(0., .21, age) * (1. - smoothstep(.61, 1., age));
    float power = fade * (.62 + .08 * sin(tau * (age + h)));
    light = vec4(power, 1.65 + .95 * a, .48 + .5 * b, depth);

    // The signed UV dimensions identify the corners of the original section plane.
    // Shrink it on the GPU to rasterize only a 32 px square around the moving mote.
    offset = sign(inUv0.xy) * vec2(16., -16.);
    uv = (center + offset) / 256.;
    vec3 pos = inPosition;
    pos.xz += (uv - .5) * vec2(1., -1.) * abs(inUv0.xy) - .5 * inUv0.xy;
    gl_Position = camera.ViewProj * push.modelMatrix * vec4(pos, 1.);
}
