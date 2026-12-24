#version 450
layout(location=0) flat in vec4 motion;
layout(location=1) in vec2 vUv;
layout(location=0) out vec4 outColor;
#include "RFE_Furnace.glsl"
layout(set=2,binding=1) uniform sampler2D _MainTex;

vec4 part(vec2 p,float pixel){
    return textureGrad(_MainTex,p/1024.,vec2(pixel/1024.,0.),vec2(0.,pixel/1024.));
}

bool inside(vec2 p,vec2 extent){return all(lessThan(abs(p),extent));}

vec4 halo(vec2 p,vec2 radius,float intensity){
    vec2 q=p/radius;
    float r=dot(q,q);
    return vec4(1.,.35+.36*exp(-6.*r),.08,intensity*(1.-smoothstep(0.,1.,r)));
}

vec4 over(vec4 a,vec4 b){
    float opacity=b.a+a.a*(1.-b.a);
    return vec4(mix(a.rgb,b.rgb,b.a/max(.00001,opacity)),opacity);
}

vec4 blower(vec2 offset,float t,float duration,float pixel,float direction){
    // Integrate the speed ramps, keeping the same phase across adjacent bills.
    float run=min(t,duration),up=min(run,.7),down=clamp(t-duration,0.,.6);
    float angle=(max(0.,run-.7)+up*up/1.4)*6.3;
    if(down>0.){
        // Choose the final resting blade once, using the speed at shutdown.
        const float pitch=1.25663706;
        float speed=6.3*up/.7;
        float rest=angle+.3*speed;
        angle+=speed*(down-down*down/1.2)+smoothstep(0.,.6,down)*(round(rest/pitch)*pitch-rest);
    }
    float c=cos(angle),s=direction*sin(angle);
    return part(vec2(956.,310.)+mat2(c,-s,s,c)*offset,pixel);
}

vec4 moltenMetal(vec2 q,float t,float heat,float feed,float pixel){
    // Local coordinates on the elliptical bath. The melt keeps circulating
    // between bills, while a fresh charge is tied to a single slag recipe.
    float a=.96*t;
    vec2 axis=vec2(cos(a),sin(a));
    float r=length(q-vec2(.14*axis.x,.12));
    vec3 metal=mix(vec3(1.,.94,.54),vec3(1.,.56,.11),smoothstep(0.,.68,r));
    metal=mix(metal,vec3(.62,.15,.05),smoothstep(.55,1.18,r));
    vec2 v=mat2(axis.x,-axis.y,axis.y,axis.x)*q;
    float wave=sin(18.*r+3.*v.y);
    metal+=vec3(.05,.27,.15)*smoothstep(.84,.99,wave)*smoothstep(.14,.58,abs(v.x));
    vec4 color=vec4(metal,heat);
    if(feed>=0. && feed<3.18){
        float size=1.-smoothstep(.68,3.18,feed);
        float height=1.16*(1.-smoothstep(0.,.54,feed));
        for(int i=0;i<3;i++){
            float phase=.82+2.0943951*float(i)+.18*a;
            vec2 center=.45*vec2(cos(phase),sin(phase))+vec2(0.,.06-height);
            vec2 stone=(q-center)*vec2(50.,38.)/max(size,.01);
            if(inside(stone,vec2(21.))){
                vec4 slag=part(stone+vec2(864.,462.),pixel/max(size,.01));
                slag.rgb=mix(slag.rgb,metal,1.-size);
                color=over(color,slag);
            }
        }
    }
    return color;
}

vec4 induction(vec2 p,float pixel){
    float t=motion.x,heat=motion.y,feed=fx._Stock.y;
    bool powered=fx._Stock.z>0.;
    vec2 fan=p-vec2(p.x<200.?56.:344.,93.);
    if(t>0. && dot(fan,fan)<576.){
        // Both hubs use the industrial rotor, scaled to the smaller housings.
        const float scale=49./(40.*.75*.91);
        return over(vec4(.153,.204,.235,1.),blower(fan*scale,t,fx._Stock.w,pixel*scale,p.x>200.?-1.:1.));
    }
    vec2 mouth=p-vec2(200.,73.);
    if(inside(mouth,vec2(112.,79.))){
        vec2 q=(mouth-vec2(0.,6.86))/vec2(69.93,40.08);
        if(dot(q,q)<1.)return moltenMetal(q,t,heat,feed,pixel);
        return halo(mouth,vec2(112.,79.),heat*.45);
    }
    if(powered && motion.w>0.){
        bool lower=p.y>220.;
        vec2 band=p-vec2(200.,lower?256.:184.);
        float halfWidth=lower?65.13:51.71;
        if(inside(band,vec2(halfWidth+16.,14.))){
            float x=clamp(band.x,-halfWidth,halfWidth);
            float d=length(band-vec2(x,0.));
            float u=fract(t*.62+(lower?.42:0.));
            float pulse=max(0.,1.-abs(band.x-(2.*u-1.)*halfWidth)/28.)*sin(3.14159*u);
            float core=1.-smoothstep(2.8-.5*pixel,2.8+.5*pixel,d);
            float glow=(1.-smoothstep(0.,12.,d))*pulse;
            return vec4(mix(vec3(.34,.87,1.),vec3(.92,1.,1.),pulse),motion.w*max(core,.68*glow));
        }
    }
    vec2 window=p-vec2(200.,298.);
    if(heat>0. && inside(window,vec2(71.,19.))){
        float d=length(window-vec2(clamp(window.x,-45.,45.),0.));
        float hot=1.-smoothstep(0.,60.,abs(window.x-14.*cos(3.*t)));
        vec4 glass=vec4(1.,.4+.42*hot,.1+.23*hot,heat*(1.-smoothstep(4.,6.,d)));
        return over(halo(window,vec2(71.,19.),.36*heat),glass);
    }
    vec2 panel=(p-vec2(200.,332.))/1.2;
    if(powered && inside(panel,vec2(43.,16.))){
        float bar=floor((panel.x+16.)/13.);
        if(bar<0. || heat>.05+.24*bar){
            vec4 cell=part(panel+vec2(900.,230.),pixel/1.2);
            if(bar<0.)cell.rgb=cell.rbg*vec3(.8,1.27,1.);
            return cell;
        }
    }
    return vec4(0.);
}

void main(){
    // Signed FurnaceKind: 0 bellows, +/-1 blower, +/-2 induction.
    bool industrial=abs(fx._Stock.z)>.5;
    vec2 uv=vUv;
    if(abs(fx._Stock.z)>1.5){
        vec4 electric=induction(uv*414.-7.,fwidth(uv.x)*414.);
        if(electric.a<.005)discard;
        outColor=electric;
        return;
    }
    vec2 p=industrial ? uv*414.+vec2(-7.,23.) : uv*vec2(400.,632.)-vec2(0.,86.);
    float pixel=fwidth(p).x;
    float t=motion.x,heat=motion.y,fire=motion.z;
    float angle=t*(industrial ? 4.00202886 : 2.41660973),blast=motion.w*max(0.,sin(angle-.3));
    vec4 color=vec4(0.);
    vec2 rack=industrial ? (p-vec2(7.,9.))/vec2(.87,.84) : p;
    if(fx._Stock.x>0. && inside(rack-vec2(84.,237.),vec2(75.,151.))){
        float i=fx._Stock.x-1.;
        color=part(rack-vec2(6.,82.)+vec2(mod(i,5.)*156.,floor(i/5.)*310.),industrial ? pixel/.85 : pixel);
    }
    if(industrial){
        vec2 rotor=p-vec2(342.,266.);
        if(dot(rotor,rotor)<1681.)color=blower(rotor,t,fx._Stock.w,pixel,1.);
        vec2 panel=p-vec2(66.,353.);
        if(fx._Stock.z>0. && inside(panel,vec2(43.,16.))){
            float bar=floor((p.x-50.)/13.);
            if(bar<0. || heat>.05+.24*bar)color=part(panel+vec2(900.,230.),pixel);
        }
    }else if(inside(p-vec2(346.,328.),vec2(48.,79.))){
        float frame=round(9.5*(1.+cos(angle))*motion.w);
        vec2 cell=vec2(mod(frame,10.)*100.,620.+floor(frame/10.)*164.);
        color=part(p-vec2(296.,246.)+cell,pixel);
    }

    float axis=industrial ? 218. : 239.;
    vec2 head=p-vec2(axis,109.);
    if(heat>0. && inside(head,vec2(82.,61.))){
        color=over(color,halo(head,vec2(82.,61.),heat*(.4+.10*blast)));
        if(inside(head,vec2(57.,24.))){
            vec4 coals=part(head+vec2(870.,155.),pixel);
            coals.a*=heat*(.78+.16*sin(t*7.+head.x*.2));
            color=over(color,coals);
        }
    }
    float feed=fx._Stock.y;
    if(feed>=0. && feed<1.25 && inside(head,vec2(60.,65.))){
        vec2 mouth=(head+vec2(0.,20.))/vec2(59.,42.);
        if(dot(mouth,mouth)<1.){
            for(int i=0;i<3;i++){
                float drop=(feed-float(i)*.19)/.84;
                if(drop<=0. || drop>=1.)continue;
                vec2 stone=head-vec2(23.*float(i-1),-58.+drop*drop*98.);
                stone/=1.-.38*drop;
                if(inside(stone,vec2(21.)))
                    color=over(color,part(stone+vec2(864.,462.),pixel));
            }
        }
    }

    vec2 door=p-vec2(axis,379.);
    if(heat>0. && inside(door-vec2(0.,-27.),vec2(105.,86.))){
        color=over(color,halo(door+vec2(0.,26.),vec2(94.,82.),heat*(.47+.10*blast)));
        color=over(color,halo(door-vec2(0.,13.),vec2(104.,36.),heat*(.27+.15*blast)));
        // The industrial grate belongs in front of both the flame and the wood.
        bool grate=industrial && abs(door.x)<39. && min(abs(p.y-324.),abs(p.y-345.))<3.25;
        if(!grate && fire>.01 && inside(door+vec2(0.,43.),vec2(37.,35.))){
            vec2 flame=door+vec2(0.,11.);
            flame.y/=fire*(.80+.20*blast+.05*sin(8.*t)+.04*cos(12.*t));
            flame.x+=.072*flame.y*sin(5.*t+flame.y*.05);
            if(flame.y<0. && flame.y> -68.){
                vec4 f=part(flame+vec2(865.,406.),pixel);
                f.a*=min(1.,fire*4.);
                color=over(color,f);
            }
        }
        if(!grate && inside(door+vec2(0.,20.),vec2(41.,24.))){
            vec4 wood=part(door+vec2(865.,70.),pixel);
            wood.a*=min(1.,heat*6.);
            wood.rgb*=.45+.55*heat;
            color=over(color,wood);
        }
    }
    if(color.a<.005)discard;
    outColor=color;
}
