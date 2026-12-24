#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _State;      // @default = vec4(0.0,0.0,768.0,1.0)
    vec4 _Effects;    // @default = vec4(0.66,0.52,0.32,0.0)
    vec4 _Slot0;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot1;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot2;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot3;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot4;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot5;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot6;      // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _Slot7;      // @default = vec4(1.0,1.0,1.0,1.0)
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;

vec3 slot(int i) {
    if (i < 4) return (i < 2 ? (i == 0 ? u._Slot0 : u._Slot1) : (i == 2 ? u._Slot2 : u._Slot3)).rgb;
    return (i < 6 ? (i == 4 ? u._Slot4 : u._Slot5) : (i == 6 ? u._Slot6 : u._Slot7)).rgb;
}

// Source atlas units are 1/40 tile; explicit gradients prevent bleeding at row seams.
float footprint;
vec4 sprite(vec2 p) {
    float d = min(footprint, 2.0) / 256.;
    return textureGrad(_MainTex, p / 256., vec2(d,0.), vec2(0.,d));
}
vec4 dyed(vec4 tex, int i) {
    return vec4(tex.ggb + slot(i) * max(0., tex.r-tex.g), tex.a);
}
vec4 over(vec4 base, vec4 top, float opacity) {
    float a = top.a * opacity;
    float b = base.a * (1.-a);
    return vec4((top.rgb*a + base.rgb*b) / max(a+b,.0001), a+b);
}

vec4 digits(vec2 p, int value, vec3 color) {
    int count = value < 10 ? 1 : value < 100 ? 2 : value < 1000 ? 3 : value < 10000 ? 4 : 5;
    float advance = min(7.9, 32./float(count));
    float x = p.x / advance + .5*float(count);
    if (x < 0. || x >= count || abs(p.y) > 7.) return vec4(0.);
    for (int i=int(x)+1; i<count; i++) value /= 10;
    vec2 at = vec2(float(value%10)*16.+8.+(fract(x)-.5)*11.4, 10.+p.y*1.33);
    return vec4(color,sprite(at).a);
}

vec4 display(vec2 p, int kind) {
    bool full = u._State.y >= u._State.z;
    vec3 limitColor = kind == 0 ? vec3(.55,.86,.74) : kind == 1 ? vec3(.95,.77,.47) : vec3(.59,.87,.95);
    if (p.y < 4.) return digits(p-vec2(29.,-2.5),int(u._State.y),full ? vec3(1.,.51,.4) : vec3(.98,.96,.89));
    if (p.y > 6.5) return digits(p-vec2(29.,13.5),int(u._State.z),limitColor);
    return vec4(.53,.57,.56, abs(p.x-29.)<12.5 ? .75 : 0.);
}

vec4 cassette(vec2 p, float fill) {
    int row = clamp(int((p.y+45.)/18.65),0,3);
    float fraction = clamp(fill*4.-float(3-row),0.,1.);
    vec2 local = p - vec2(55.*(1.-fraction), 28.3-18.65*float(3-row));
    if (fraction <= 0. || abs(local.y)>8.4 || abs(local.x)>27.5) return vec4(0.);
    return dyed(sprite(vec2(32.,36.)+local),row);
}

vec4 pixels(vec2 p,float fill) {
    // The last occupied row grows in the same stable order as in the preview.
    const int order[8]=int[8](4,0,7,2,5,1,3,6);
    vec2 cell = (vec2(p.x,-p.y)+vec2(23.91,30.37))/vec2(5.97,6.08);
    ivec2 i=ivec2(floor(cell));
    if (i.x<0 || i.x>7 || i.y<0 || i.y>9) return vec4(0.);
    float level = clamp(fill*80.-float(i.y*8+order[i.x]),0.,1.);
    float intensity = .91+.045*float((i.x*7+i.y*3+i.x*i.y)%5);
    vec2 edge = abs(fract(cell)-.5);
    float aa = min(.17,footprint/12.);
    float alpha = 1.-smoothstep(.405-aa,.405+aa,max(edge.x,edge.y));
    return vec4(u._Slot0.rgb*intensity,alpha*level);
}

vec4 refrigerator(vec2 p, float fill) {
    int row = clamp(int((32.3-p.y)/16.11),0,3);
    int side = p.x < 0. ? 0 : 1;
    float amount = clamp(fill*8.-float(row*2+side),0.,1.);
    vec2 local = p - vec2(side==0 ? -22.85 : 1.27, 16.23-16.11*float(row));
    vec4 layer = vec4(0.);
    if (amount>0. && local.x>=-.3 && local.x<22. && local.y>.25 && local.y<14.7) {
        local.y -= 7.1*(1.-amount);
        if (local.y >= 0.) {
            layer = dyed(sprite(local+vec2(69.15,28.23)),(3-row)*2+side);
            layer.rgb = mix(layer.rgb, vec3(.53,.84,.98),.09);
        }
    }
    if (u._Effects.z>0.) layer = over(layer,sprite(vec2(96.,92.)+p),u._Effects.z);
    if (u._Effects.x>0.) layer = over(layer,sprite(vec2(32.,92.)+p),u._Effects.x);
    return layer;
}

void main() {
    vec2 p = (vUv*u._MainTex_ST.zw+u._MainTex_ST.xy-.5)*120.;
    footprint = fwidth(p.y);
    int kind = int(u._State.x);
    bool powered = u._State.w > 0.;
    float fill = clamp(u._State.y/max(1.,u._State.z),0.,1.);
    vec4 layer = vec4(0.);
    vec2 well = p+vec2(21.5,8.);
    if (abs(well.x)<27.5 && abs(well.y)<37.) {
        if (kind==0) layer = cassette(well,fill);
        else if (kind==1 && powered) layer = pixels(well,fill);
        else if (kind==2 && abs(well.x)<24.6 && abs(well.y)<33.4) layer = refrigerator(well, fill);
    }
    if (powered && abs(p.x-29.)<16.7 && p.y>=-10. && p.y<21.) layer = display(p,kind);
    if (kind==2 && u._Effects.y>0. && (p.y < -33. || p.y > 28.)) {
        float origin = p.y<0. ? -55. : 31.5;
        float y = (p.y-origin)/(.22+.78*u._Effects.y);
        if (y>=-4. && y<21.)
            layer = over(layer,sprite(vec2(p.x+192.,88.+origin+y)),min(1.,u._Effects.y*4.));
    }
    if (!powered && abs(p.x-39.)<7. && abs(p.y-44.)<8.)
        layer = sprite(p+vec2(66.,-8.));
    if (powered && fill>=1. && p.y>=39. && p.y<51. && abs(p.x-43.6+(p.y-45.)*.7)<1.8)
        layer = vec4(1.,.51,.4,1.);
    if (layer.a<.005) discard;
    outColor = layer;
}
