#version 450
#include "RFE_Aquaculture.glsl"
layout(location=0) in vec4 vColor;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _MainTex_ST; // @default = vec4(0.0,0.0,1.0,1.0)
    vec4 _TankRow; // @default = vec4(0.0,0.0,0.0,0.0)
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;
layout(set=2,binding=2) uniform sampler2D _Fish;
layout(set=2,binding=3) uniform sampler2D _TankData;

vec4 state(int column) {
    return texelFetch(_TankData,ivec2(column,int(u._TankRow.x)),0);
}
float hash(vec2 p) {
    vec3 a=fract(p.xyx*vec3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return fract((a.x+a.y)*a.z);
}
float noise2d(vec2 p) {
    vec2 i=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);
}
float box(vec2 p,vec2 extent,float radius) {
    vec2 d=abs(p)-extent+radius;
    return length(max(d,0.))+min(max(d.x,d.y),0.)-radius;
}
float mask(float distanceToEdge,float pixel) {
    return 1.-smoothstep(-.55*pixel,.55*pixel,distanceToEdge);
}

vec3 caustics(vec2 p,float t,bool sea) {
    vec2 uv=p*(7./658.);
    float a=.1*sin(.46*t)+(sea ? .19*t+.13*sin(length(p)*.012+t) : 0.);
    uv=mat2(cos(a),-sin(a),sin(a),cos(a))*uv;
    if(!sea)uv.y-=t*.62;
    vec2 wobble=vec2(noise2d(uv*.68+.31*t),noise2d(uv*.72+8.-.32*t));
    vec2 w=uv+1.17*wobble;
    float grade=noise2d(uv*.8+wobble-t*.19);
    float m=noise2d(w*.52+t*.21);
    vec2 folds=abs(vec2(noise2d(w*1.57+.37*t),noise2d(w.yx*1.83-t*.44))-vec2(.55,.47));
    float ridge=min(folds.x,folds.y);
    float rim=pow(max(0.,1.-ridge*3.4),4.)*(.30+.70*grade);
    float lens=pow(max(0.,1.-ridge*8.),3.)*smoothstep(.25,.93,m);
    float wave=noise2d(w*vec2(2.8,6.)+vec2(.34,.5)*t);
    float glint=smoothstep(.69,.96,wave)*smoothstep(.52,.86,grade);
    return vec3(.017,.067,.081)*grade+vec3(.13,.29,.30)*(rim*.34+lens*.50)+vec3(.31,.48,.52)*glint;
}

// Material coordinates of a swimming body. Curvature follows the turn
// behind the gills. A traveling muscle wave increases toward the tail.
vec4 body(vec2 point,vec2 dir,float len,vec4 motion,bool sea,float pixel) {
    vec2 q=vec2(dot(point,dir),dot(point,normalTo(dir)))/len;
    float along=.2-q.x;
    if(along<-.04 || along>1.13 || abs(q.y)>.68)return vec4(0.);
    float aft=max(0.,along-.2);
    float turn=clamp(motion.y*(sea ? .69 : .82),-1.1,1.1);
    float bend=turn*aft*aft*.59;
    float beat=motion.x-6.3*along;
    float swing=motion.w*(sea ? .089 : .107);
    float wave=swing*along*along*sin(beat);
    float slope=turn*aft*1.18+swing*along*(2.*sin(beat)-6.3*along*cos(beat));
    float dy=q.y-bend-wave;
    float x=along+.20*turn*turn*aft*aft*aft+clamp(slope*dy,-.06,.06);
    vec2 uv=vec2(456.-400.*x,(sea ? 384. : 128.)+400.*dy*inversesqrt(1.+slope*slope))/512.;
    if(abs(uv.y-(sea ? .75 : .25))>.24 || abs(uv.x-.5)>.495)return vec4(0.);
    return textureLod(_Fish,uv,max(0.,log2(pixel*400./len)));
}

vec3 swimmers(vec3 color,vec2 p,bool sea,float pixel) {
    for(int i=0;i<fishCount(sea);i++) {
        vec4 f=state(1+i);
        float len=bodyLength(i,sea);
        vec2 q=p-f.xy;
        if(dot(q,q)>1.18*len*len)continue;
        vec4 m=state(7+i);
        vec2 forward=axis(f.z);
        if(pixel<10.) {
            vec2 offset=vec2(5.,11.)+vec2(12.,25.)*m.z;
            float shadow=body(q-offset,forward,len,m,sea,pixel).a;
            color=mix(color,vec3(.003,.09,.14),shadow*(.39-.21*m.z));
        }
        vec4 skin=body(q,forward,len,m,sea,pixel);
        color=mix(color,skin.rgb,skin.a*(1.-.17*m.z));
    }
    return color;
}

// Tiny air pockets and highlights in a moving field of turbulent water.
float air(vec2 p,float t,float pixel) {
    vec2 id=floor(p);
    vec2 d=fract(p)-.5;
    float seed=hash(id);
    d+=.19*vec2(sin(seed*32.+t),cos(seed*127.+t));
    float r=(.12+.21*seed)*(.81+.18*sin(t*4.+seed*75.));
    float ring=mask(abs(length(d)-r)-.059,pixel);
    float shine=mask(length(d+vec2(.06,.09))-.095,pixel);
    return (.58*ring+.75*shine)*smoothstep(.26,.80,seed);
}
vec3 current(vec3 color,vec2 q,float t,float pixel) {
    // Local +X is downstream from a nozzle.
    if(q.x<0. || q.x>201. || abs(q.y)>86.)return color;
    float w=q.x;
    float n=noise2d(vec2(w*.039-t*4.2,q.y*.16));
    float jet=mask(abs(q.y)-9.-w*.105-4.*n,pixel)*(1.-smoothstep(42.,70.,w));
    color=mix(color,mix(vec3(.23,.65,.89),vec3(.93,1.,1.),n),jet);
    float d=length((q-vec2(63.,0.))*vec2(.86,1.));
    float foam=1.-smoothstep(9.,40.,d+14.*(n-.5));
    float pearls=air((q-vec2(t*31.,0.))/13.,t*2.,pixel/13.);
    float ring=pow(.5+.5*cos(.21*d-t*8.),10.)*(1.-smoothstep(20.,99.,d));
    color=mix(color,vec3(.74,.95,1.),.32*ring+.72*foam);
    return mix(color,vec3(.90,1.,1.),min(1.,pearls*(1.-smoothstep(22.,73.,d))));
}
vec3 cascade(vec3 color,vec2 q,float t,float pixel) {
    if(q.y<0. || q.y>222. || abs(q.x)>197.)return color;
    float n=noise2d(vec2(q.x*.126,q.y*.033-3.5*t));
    float sheet=mask(abs(q.x)-134.,pixel)*(1.-smoothstep(77.,94.,q.y));
    float strength=smoothstep(0.,75.,q.y);
    vec3 fall=mix(vec3(.017,.16,.22),vec3(.27,.73,.78),strength);
    fall+=vec3(.32,.38,.39)*smoothstep(.46,.9,n)*smoothstep(2.,17.,q.y);
    color=mix(color,fall,sheet);
    float y=q.y-90.+q.x*q.x*.00086;
    float depth=abs(q.y-89.)+max(abs(q.x)-121.,0.)*.6;
    float patchiness=noise2d(q*.069-vec2(0.,2.1*t));
    float foam=1.-smoothstep(6.,37.,depth+26.*(patchiness-.5));
    float ring=pow(.5+.5*cos(.20*y-6.3*t),9.)*(1.-smoothstep(100.,192.,abs(q.x)));
    color=mix(color,vec3(.50,.90,.87),.31*ring*smoothstep(4.,25.,y)*(1.-smoothstep(14.,100.,y)));
    color=mix(color,vec3(.85,1.,.97),foam*(.49+.50*n));
    float pearls=air((q-vec2(0.,t*36.))/14.,t*1.4,pixel/14.);
    return mix(color,vec3(.91,1.,1.),min(1.,pearls*(1.-smoothstep(11.,101.,depth))*smoothstep(59.,86.,q.y)));
}

vec3 food(vec3 c,vec2 p,bool sea,float pixel) {
    vec2 source=vec2(sea ? 169. : 198.,705.);
    for(int i=0;i<pelletCount(sea);i++) {
        vec4 m=state(13+i);
        float age=m.z;
        if(age<-.48 || m.w>=RippleDuration)continue;
        float k=clamp(1.+age/.48,0.,1.);
        vec2 at=mix(source,m.xy,k);
        at.y-=272.*k*(1.-k);
        vec2 q=p-at;
        float d=length(q*vec2(1.,1.21));
        bool bitten=m.w>=0.;
        float ring=bitten ? m.w : age;
        if(ring>=0. && ring<RippleDuration) {
            float fade=1.-ring/RippleDuration;
            float r=ring*(bitten ? 51. : 31.);
            c=mix(c,vec3(.8,1.,1.),mask(abs(d-r)-1.5,pixel)*fade*(bitten ? .94 : .62));
            if(bitten && ring<.36 && d<36.) {
                // A brief burst of droplets rises from the actual bite.
                float t=ring/.36;
                vec2 arc=q+vec2(0.,52.*t*(1.-t));
                arc.x=abs(arc.x);
                float spray=mask(length(arc-vec2(18.,-6.)*t)-3.1,pixel);
                spray+=mask(length(arc-vec2(6.,-16.)*t)-2.5,pixel);
                c=mix(c,vec3(.95,1.,1.),min(1.,spray)*(1.-t));
            }
        }
        if(bitten || d>19.)continue;
        c*=1.-.32*mask(length(q-vec2(3.,6.))-5.7,pixel);
        c=mix(c,vec3(.32,.14,.04),mask(length(q)-6.3,pixel));
        c=mix(c,vec3(.98,.56,.11),mask(length(q)-4.8,pixel));
        c=mix(c,vec3(1.,.95,.53),mask(length(q+vec2(1.,2.))-2.6,pixel));
    }
    return c;
}
void main() {
    bool sea=u._TankRow.y>.5;
    vec2 uv=vec2(vUv.x,1.-vUv.y);
    vec2 p=uv*887.;
    float pixel=max(.01,length(dFdx(p)));
    vec4 h=state(0);
    float t=h.y;
    bool power=h.w>.5;
    bool feeding=h.z>=0.;
    vec2 d=p-basin(sea);
    float edge=sea ? (length(d/vec2(311.,286.))-1.)*286. : box(p-vec2(489.,433.),vec2(304.,282.),49.);
    if(!sea)edge=max(edge,-box(p-vec2(192.,723.),vec2(90.,51.),14.));
    bool waterfall=!sea && power && abs(p.x-483.)<134. && p.y>131. && p.y<215.;
    bool flight=feeding && h.z<2.4 && p.x>139. && p.x<665. && p.y>175. && p.y<711.;
    vec2 led=p-vec2(sea ? 401. : 425.,802.);
    vec2 hopper=p-vec2(sea ? 169. : 198.,705.);
    bool lamps=power && abs(led.x-21.)<58. && abs(led.y)<34.;
    bool dispenser=power && feeding && h.z<2.25 && abs(hopper.x)<27. && abs(hopper.y)<12.;
    bool filters=sea && power && abs(abs(p.x-443.)-318.)<46. && abs(p.y-149.)<24.;
    if(edge>0. && !waterfall && !flight && !lamps && !dispenser && !filters)discard;
    vec4 base=textureLod(_MainTex,uv,max(0.,log2(pixel)));
    vec3 c=base.rgb;
    if(edge<=0.) {
        c=swimmers(c,p,sea,pixel);
        if(power && pixel<16.)c+=.63*caustics(d,t*.63,sea)*smoothstep(0.,27.,-edge);
    }
    if(power && (edge<=0. || waterfall)) {
        if(sea) {
            vec2 origin=vec2(d.x>0. ? (d.y>0. ? 659. : 674.) : (d.y>0. ? 225. : 209.),d.y>0. ? 606. : 251.);
            vec2 dir=normalize(-sign(d)*vec2(1.,.84));
            vec2 q=vec2(dot(p-origin,dir),dot(p-origin,normalTo(dir)));
            if(q.x<1. && abs(q.y)<25.)discard;
            c=current(c,q,t,pixel);
            float r=length(d*vec2(1.,1.06));
            if(r>206.)c+=.14*smoothstep(.64,.89,noise2d(vec2(atan(d.y,d.x)*6.-t*2.3,r*.157)));
        } else c=cascade(c,p-vec2(483.,131.),t,pixel);
    }
    if(filters)c+=.24*air((p+vec2(0.,31.*t))/14.,t,pixel/14.);
    if(feeding)c=food(c,p,sea,pixel);
    if(lamps) {
        c+=vec3(.11,.69,.20)*exp(-.0042*dot(led,led))*(.86+.14*sin(2.71*t));
        led.x-=43.;
        if(feeding&&h.z<2.25)c+=vec3(.86,.51,.09)*exp(-.0038*dot(led,led))*(.68+.32*cos(16.*h.z));
    }
    if(dispenser)c+=vec3(.67,.48,.34)*mask(box(hopper,vec2(20.,5.),2.),pixel)*(.74+.26*cos(16.*h.z));
    outColor=vec4(c,base.a);
}
