#version 450
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;

layout(set=2,binding=0) uniform MaterialUniforms
{
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    // Start time (elapsed time when stopped), progress, power, contents (plain / hops / icons).
    vec4 _Batch;      // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _Aspect;     // @default = vec4(1.0,1.0,0.0,0.0)
    vec4 _FirstTint;  // @default = vec4(1.0,1.0,1.0,1.0)
    vec4 _SecondTint; // @default = vec4(1.0,1.0,1.0,1.0)
    float _GameTime;
} kettle;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _FirstTex;  // @default = white
layout(set=2,binding=3) uniform sampler2D _SecondTex; // @default = white

const float TAU = 6.28318531;

mat2 turn(float angle)
{
    vec2 cs = vec2(cos(angle),sin(angle));
    return mat2(cs.x,cs.y,-cs.y,cs.x);
}

vec3 over(vec3 back, vec4 front)
{
    return mix(back,front.rgb,front.a);
}

vec4 atlas(vec2 p, float pixel)
{
    float d = pixel / 1254.;
    return textureGrad(_MainTex,p / 1254.,vec2(d,0.),vec2(0.,d));
}

// Hop cones float on the surface. Other item graphics may depict bags or crates.
vec3 hop(vec3 color, vec2 p, float pixel, bool first, float angle)
{
    // Keep the sample inside the transparent gutter between the cone and the dial.
    if (dot(p,p) > 72.*72.) return color;
    vec2 q = turn((first ? -.48 : .42) + .29 * sin(2.*angle)) * p;
    return over(color,atlas(vec2(814.,204.) + q*1.94,pixel*1.94));
}

vec4 panel(vec2 p, float pixel)
{
    vec2 delta = abs(p) - vec2(142.,46.);
    float edge = length(max(delta,0.)) + min(0.,max(delta.x,delta.y)) - 24.;
    if (edge > 0.) discard;
    vec3 color = mix(vec3(.055,.114,.153),vec3(.006,.009,.014),smoothstep(-16.,-7.,edge));
    bool pair = kettle._Aspect.y > 0.;
    bool first = !pair || p.x < 0.;
    vec2 q = p - vec2(pair ? (first ? -74. : 74.) : 0.,0.);
    float aspect = first ? kettle._Aspect.x : kettle._Aspect.y;
    vec2 size = 126. * min(vec2(aspect,1./aspect),vec2(1.));
    vec2 uv = q / size + .5;
    if (any(lessThan(uv,vec2(0.))) || any(greaterThan(uv,vec2(1.)))) return vec4(color,1.);
    vec2 d = pixel / size;
    vec4 item = first
        ? textureGrad(_FirstTex,uv,vec2(d.x,0.),vec2(0.,d.y))*kettle._FirstTint
        : textureGrad(_SecondTex,uv,vec2(d.x,0.),vec2(0.,d.y))*kettle._SecondTint;
    return vec4(over(color,item),1.);
}

vec3 bowl(vec2 q, float pixel, float time)
{
    float angle = TAU * fract(time / 6.);
    vec2 flow = turn(-angle) * q;
    vec2 rotor = turn(-2.*angle) * q;
    vec3 liquid = atlas(vec2(320.,935.) + flow,pixel).rgb;
    if (kettle._Batch.w != 1.)
    {
        // A neutral mixture also works for grain, sauces and recipes without item icons.
        float light = dot(liquid,vec3(.3,.6,.1));
        liquid = mix(vec3(.28,.16,.09),vec3(1.,.90,.63),light);
    }
    if (dot(q,q) < 275.*275.)
        liquid = over(liquid,atlas(vec2(320.) + rotor,pixel));

    if (kettle._Batch.w == 1.)
    {
        vec2 offset = turn(angle) * vec2(161.,-122.);
        liquid = hop(liquid,q + offset,pixel,true,angle);
        liquid = hop(liquid,q - offset,pixel,false,angle);
    }
    if (kettle._Batch.z == 0.) liquid *= .58;
    return over(liquid,atlas(vec2(931.,935.) + q,pixel));
}

void main()
{
    vec2 p = (vUv * kettle._MainTex_ST.zw + kettle._MainTex_ST.xy) * 1254.;
    vec2 width = fwidth(p);
    float pixel = max(width.x,width.y);
    vec2 q = (p-vec2(627.,451.))/vec2(1.195,1.06355);
    bool powered = kettle._Batch.z > 0.;
    if (dot(q,q) <= 294.*294.)
    {
        float time = powered ? max(0., kettle._GameTime - kettle._Batch.x) : kettle._Batch.x;
        outColor = vec4(bowl(q,pixel*.9,time),1.);
    }
    else if (powered && distance(p,vec2(1056.,785.)) < 72.)
    {
        vec2 dial = (p-vec2(1056.,785.))/.98;
        vec3 face = atlas(vec2(1090.,173.)+dial,pixel).rgb;
        vec2 needle = turn(radians(90. - 186.*kettle._Batch.y)) * dial;
        float edge = max(abs(needle.x) - 8. - needle.y*.07,abs(needle.y+23.) - 39.);
        float aa = min(pixel*.52,8.);
        face = mix(face,vec3(.81,.14,.08),1.-smoothstep(-aa,aa,edge));
        face = mix(face,vec3(.14,.08,.05),1.-smoothstep(14.-aa,14.+aa,length(dial)));
        outColor = vec4(face,1.);
    }
    else if (powered && p.x > 852. && p.x < 1078. && p.y > 1010. && p.y < 1120.)
        outColor = atlas(p-vec2(871.,1029.)+vec2(936.,375.),pixel);
    else if (powered && kettle._Batch.w == 2. && p.y > 980. && p.x < 486.)
        outColor = panel(p-vec2(290.,1059.),pixel);
    else discard;
    if (outColor.a < .005) discard;
}
