#version 450

layout(location = 0) in vec4 contacts;
layout(location = 1) in vec2 ground;
layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _Color;              // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _PollutionTintColor; // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _BurnColor;          // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _BurnScale;          // @default = vec4(1.0, 1.0, 1.0, 1.0)
    float _IsPolluted;
    float _Slope;
    float _Wear;
} surface;

layout(set = 2, binding = 1) uniform sampler2D _MainTex;
layout(set = 2, binding = 2) uniform sampler2D _BurnTex;

// The same map coordinates drive both materials. No cell seed, time or camera input.
float hash(vec2 p)
{
    vec3 h = fract(p.xyx * vec3(.1031, .11369, .13787));
    h += dot(h, h.yzx + 19.19);
    return fract((h.x + h.y) * h.z);
}

float noiseAt(vec2 p)
{
    vec2 i = floor(p), f = fract(p);
    vec2 t = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1,0)), t.x),
               mix(hash(i + vec2(0,1)), hash(i + 1.0), t.x), t.y);
}

vec3 finishEdge(vec3 paint, float pixel, float chips, float grain)
{
    // Each channel holds one side in bits 0..2 and a diagonal contact in bits 3..4.
    ivec4 packedEdges = ivec4(contacts * 255.0 + .5);
    if (all(equal(packedEdges, ivec4(0))) || all(equal(packedEdges, ivec4(255)))) return paint;
    vec2 p = fract(ground);
    vec4 dist = vec4(p.x, 1.0 - p.x, p.y, 1.0 - p.y);
    vec2 corner = min(p, 1.0 - p);
    if (min(corner.x, corner.y) > .18) return paint;
    float aa = max(.003, pixel * .55);
    vec4 sides = vec4(packedEdges & 7);
    // Evaluate joints independently so a painted line cannot interrupt a dirt edge.
    vec4 joint = 1.0 - step(.5, abs(sides - 2.0));
    vec4 tint = 1.0 - step(.5, abs(sides - 1.0));
    vec4 width = .019 * joint + .008 * tint;
    vec4 cut = (1.0 - smoothstep(width - aa, width + aa, dist)) * (.44 * joint + .19 * tint);
    paint *= 1.0 - max(max(cut.x, cut.y), max(cut.z, cut.w));

    vec4 soilDist = dist + (1.0 - step(2.5, sides));
    float d = min(min(soilDist.x, soilDist.y), min(soilDist.z, soilDist.w));
    float kind = d == soilDist.x ? sides.x : d == soilDist.y ? sides.y :
                 d == soilDist.z ? sides.z : sides.w;
    int index = (p.x > .5 ? 1 : 0) + (p.y > .5 ? 2 : 0);
    int diagonal = packedEdges[index] >> 3;
    if (d > .18 && diagonal != 0)
    {
        d = length(corner);
        kind = float(diagonal + 2);
    }
    if (d > .18) return paint;
    // A chipped lip and a shallow band of grit inside the finished edge.
    corner = vec2(min(soilDist.x, soilDist.y), min(soilDist.z, soilDist.w));
    d -= .024 * (1.0 - smoothstep(.0, .095, max(corner.x, corner.y)));
    float rim = .044 + surface._Wear * (.071 * chips + .046 * grain);
    vec3 grit = kind > 3.5 ? vec3(.62,.52,.39) : vec3(.32,.23,.16);
    float dust = 1.0 - smoothstep(rim - aa, rim + .084 + aa, d);
    paint = mix(paint, grit, dust * (.53 + .30 * grain));
    float contact = 1.0 - smoothstep(rim - aa, rim + aa, d);
    float bevel = 1.0 - smoothstep(0.0, .018 + aa, abs(d - rim - .014));
    return paint * (1.0 - .42 * contact) + .063 * bevel;
}

void main()
{
    float wear = surface._Wear;
    float pixel = max(fwidth(ground.x), fwidth(ground.y));
    float detail = 1.0 - smoothstep(.018, .09, pixel);
    float cloud = noiseAt(ground * .79) - .5;
    float chips = noiseAt(ground * 6.7) - .5;
    float grain = (noiseAt(ground * 39.0) - .5) * detail;
    vec2 scuffUV = mat2(.8, .6, -.6, .8) * ground;
    float scratch = smoothstep(.85,.98,noiseAt(scuffUV * vec2(4.5,62.0))) * detail;
    float pits = smoothstep(.30,.53,grain + .27 * chips) * detail;
    float tone = .055 * cloud + .024 * chips + .072 * grain;
    vec3 color;
    if (surface._Slope == 0.0)
    {
        color = surface._Color.rgb + tone;
        float marks = clamp(.60 * scratch + .90 * pits, 0.0, 1.0);
        color = mix(color, vec3(.36,.35,.33), wear * marks);
        color -= wear * (.065 * scratch + .085 * pits);
    }
    else
    {
        // One period per cell. Center the painted band at the midpoint of every
        // side so reflections agree across either axis, including at corners.
        float phase = ground.x - surface._Slope * ground.y;
        float aa = max(.001, .5 * fwidth(phase));
        float distance = abs(fract(phase) - .5);
        float width = .215 + wear * (.018 * chips + .024 * grain);
        float paint = 1.0 - smoothstep(width - aa, width + aa, distance);
        float loss = smoothstep(.30,.50,grain + chips * .39 + cloud * .22);
        paint *= 1.0 - wear * clamp(1.4 * loss + .76 * scratch, 0.0, 1.0);
        vec3 steel = vec3(.125,.153,.161);
        vec3 yellow = vec3(.902,.667,.188);
        color = mix(steel, yellow, paint) + tone + wear * .063 * scratch;
    }
    color = finishEdge(color, pixel, chips, grain);
    if (surface._IsPolluted > .5)
    {
        vec2 uv = ground * vec2(1.0,-1.0) * surface._BurnScale.xy / 16.0;
        vec4 dirt = texture(_BurnTex, uv);
        color -= (1.0 - dirt.rgb * surface._BurnColor.rgb) * dirt.a * surface._BurnColor.a;
        color *= surface._PollutionTintColor.rgb;
    }
    outColor = vec4(clamp(color, 0.0, 1.0), 1.0);
}
