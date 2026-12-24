#version 450

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0, 0.0, 1.0, 1.0)
    float _GameTime;
} screen;
layout(set = 2, binding = 1) uniform sampler2D _MainTex;

void main()
{
    // Local coordinates in the 185 x 74 glass, measured from its centre.
    vec2 p = (vUv - .5) * vec2(185., 74.);
    float pixel = max(.5, fwidth(p.x));
    vec2 size = vec2(textureSize(_MainTex, 0));
    vec2 uv = .5 + vec2(p.x,-p.y) * max(size.x, size.y) / (size * 74.);
    vec4 part = texture(_MainTex, clamp(uv, .001, .999));
    vec2 edge = abs(p);
    if (any(greaterThan(abs(uv - .5), vec2(.5)))) part.a = 0.;

    vec3 color = mix(vec3(.14,.28,.32), vec3(.042,.13,.16), smoothstep(0.,103.,length(p)));
    vec2 grid = abs(mod(p, 16.) - 8.);
    color += vec3(.025,.047,.05) * (1. - smoothstep(.0, pixel, min(grid.x,grid.y))) / pixel;
    vec2 mark = edge - vec2(51.,29.);
    float corner = max(max(mark.x,mark.y),max(-max(mark.x,mark.y),-min(mark.x,mark.y)-8.));
    color = mix(color,vec3(.37,.61,.63),1.-smoothstep(.1, pixel, corner));
    color = mix(color,part.rgb,part.a);

    // One round trip in 216 ticks. Game time follows game speed and pause.
    float x = -54. * cos(mod(screen._GameTime,3.6) * (6.2831853 / 3.6));
    float distanceToBeam = abs(p.x-x);
    float width = edge.y > 34.6 ? 3.6 : max(1.2,.52*pixel);
    float line = 1.-smoothstep(width-.5*pixel,width+.5*pixel,distanceToBeam);
    float halo = 1.-smoothstep(0.,14.,distanceToBeam);
    vec3 light = vec3(.62,1.,.98) * min(1.,line + .54*halo*halo);
    color += (1.-color)*light;

    // Leave the arm and the tip of the scanner in front of the glass.
    bool housing = p.x > 59.5 && p.x < 83.5 && p.y > 5.;
    bool arm = p.x >= 83.5 && p.y > 18.6 + .28 * (p.x - 71.5);
    bool tip = p.x > 63. && p.x < 80. && p.y > 1.5;
    outColor = vec4(color,(housing || arm || tip) ? 0. : 1.);
}
