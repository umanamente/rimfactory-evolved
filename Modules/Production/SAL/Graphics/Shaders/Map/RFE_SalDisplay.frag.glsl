#version 450
layout(location=0) in vec2 local;
layout(location=1) in vec2 upright;
layout(location=2) flat in vec3 status;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    float _GameTime;
} clockData;
layout(set=2,binding=1) uniform sampler2D _MainTex;

vec3 light(int id) {
    if (id < 10 || id == 17) return vec3(.51,.925,1.);
    if (id == 10) return vec3(.51,.62,.66);
    if (id == 12) return vec3(.92,.69,1.);
    if (id == 14 || id == 16) return vec3(1.,.46,.40);
    return vec3(1.,.73,.35);
}

void main() {
    int id = int(status.x);
    float pixel = max(fwidth(local.x),.01);
    vec3 base = (id < 10 || id == 17) ? vec3(.063,.22,.30) : vec3(.145,.176,.208);
    vec3 color = mix(base,vec3(.03,.078,.09),local.y/118.+.5);
    color += .015 * (1.-smoothstep(1.,3.,pixel)) * cos(local.y*1.0472);
    vec2 tile = vec2(id%8,id/8);
    vec2 uv = (tile + .5 + clamp(upright,-.52,.52)*.875) / vec2(8.,4.);
    vec2 footprint = fwidth(upright)*112.;
    float lod = clamp(log2(max(footprint.x,footprint.y)),0.,4.);
    float mask;
    if (id == 17) {
        vec4 product = texture(_MainTex,clamp(upright+.5,0.,1.));
        mask = product.a*(.56+.44*dot(product.rgb,vec3(.299,.587,.114)));
    } else {
        mask = textureLod(_MainTex,uv,lod).r;
    }
    if (max(abs(upright.x),abs(upright.y)) < .52) color = mix(color,light(id),mask);

    if (status.y >= 0. && local.y > 24.) {
        // Eight notched segments. Horizontal bars fill right, vertical bars fill up.
        float y = abs(local.y - 40.5);
        float x = local.x*status.z + 78.;
        float offset = 6.*clamp(1.-y/9.5,0.,1.);
        float n = clamp(floor((x-offset+2.)/19.25),0.,7.);
        float u = x-n*19.25;
        float edge = max(abs(u-offset-7.625)-7.625,y-9.5);
        float coverage = 1.-smoothstep(-pixel*.48,pixel*.48,edge);
        float fill = clamp(status.y*8.-n,0.,1.);
        float band = fill == 1. ? 1. : fill == 0. ? 0. :
            1.-smoothstep(-pixel*.5,pixel*.5,u-fill*21.25);
        vec3 ink = id == 13 ? vec3(1.,.65,.33) : vec3(.41,.898,1.);
        color = mix(color,mix(vec3(.20,.30,.35),ink,band),coverage);
    }
    outColor = vec4(color,1.);
}
