#version 450
#include "RFE_Aquaculture.glsl"
// One work group per tank. Columns hold the clock (0), positions and
// velocities (1-6), tail phases and bends (7-12), feed (13-27) and
// dispenser cooldown (28). The cooldown never expires a live pellet.
layout(local_size_x=16) in;
layout(set=0,binding=0,rgba32f) uniform image2D tanks;
layout(push_constant) uniform Inputs {
    int tick;
    uint visible;
    uint reset;
    uint saltwater;
    uint powered;
    uint working;
    uint beginOrder;
} inputState;

shared vec4 school[6];
// xy = position, z = time since splashdown, w = -1 if free, -2-fish
// if reserved, or time since the bite for a consumed pellet.
shared vec4 pellets[15];
shared int targets[6];

vec2 mouth(int i,bool sea) {
    vec4 f=school[i];
    return f.xy+.2*bodyLength(i,sea)*axis(f.z);
}

// Only lane zero updates reservations. Keep existing pairs, then match
// available swimmers and pellets by distance and turning cost.
void assignTargets(bool sea) {
    uint freeFish=(1u<<fishCount(sea))-1u;
    uint freeFood=0u;
    for(int j=0;j<fishCount(sea);++j)targets[j]=-1;
    for(int k=0;k<pelletCount(sea);++k) {
        vec4 p=pellets[k];
        if(p.z<0. || p.w>=0.)continue;
        if(p.w==-1.)freeFood|=1u<<k;
        else {
            int owner=int(-2.-p.w);
            targets[owner]=k;
            freeFish&=~(1u<<owner);
        }
    }
    while(freeFood!=0u && freeFish!=0u) {
        int winner=-1,goal=-1;
        float best=1e6;
        for(uint swimmers=freeFish;swimmers!=0u;swimmers&=swimmers-1u) {
            int j=findLSB(swimmers);
            vec2 forward=axis(school[j].z);
            for(uint choices=freeFood;choices!=0u;choices&=choices-1u) {
                int k=findLSB(choices);
                vec2 delta=pellets[k].xy-school[j].xy;
                float d=max(.01,length(delta));
                float cost=d-74.*dot(forward,delta)/d;
                if(cost<best) {
                    best=cost;
                    winner=j;
                    goal=k;
                }
            }
        }
        if(winner<0)break;
        targets[winner]=goal;
        pellets[goal].w=-2.-float(winner);
        freeFish&=~(1u<<winner);
        freeFood&=~(1u<<goal);
    }
}

vec4 spawnFish(int i,bool sea,float seed) {
    float a=seed+float(i)*(sea ? 2.0944 : 1.29);
    float r=sea ? 168.+float(i)*12. : (i<4 ? 187. : 88.);
    return vec4(basin(sea)+r*axis(a),a+spin(i,sea)*Tau*.25,sea ? 82. : 60.);
}

vec4 steer(int i,bool sea,float t,float dt,float seed,int target,inout vec4 motion) {
    vec4 f=school[i];
    vec2 pos=f.xy;
    vec2 forward=axis(f.z);
    float len=bodyLength(i,sea);
    vec2 nose=pos+.2*len*forward;
    vec2 rel=pos-basin(sea);
    float r=max(.1,length(rel));
    float phase=seed+3.71*float(i)+t;
    float targetR=(sea ? 169. : (i<4 ? 181. : 95.))+23.*sin(.71*phase)+16.*cos(2.*atan(rel.y,rel.x)-.56*phase);
    vec2 wish=(normalTo(rel)*spin(i,sea)+rel*clamp((targetR-r)*.018,-1.5,1.5))/r;
    float cruise=(sea ? 87. : 65.)*(1.+.16*sin(.88*phase)+.11*cos(1.72*phase));
    bool hunting=target>=0;
    float avoidance=1.;
    if(hunting) {
        vec2 delta=pellets[target].xy-pos;
        float d=max(.01,length(delta));
        wish=d>.01 ? delta/d : forward;
        // Brake while turning and back up a little if the pellet is under
        // the head. At the bite, steering must win over separation forces.
        float gap=d-.2*len;
        avoidance=.52*smoothstep(12.,98.,gap);
        cruise=clamp(1.86*gap,-32.,sea ? 166. : 143.);
        cruise*=mix(.18,1.,smoothstep(-.45,.92,dot(forward,wish)));
    }
    vec2 avoid=vec2(0.);
    for(int j=0;j<fishCount(sea);j++) {
        if(i==j)continue;
        vec4 other=school[j];
        vec2 behind=axis(other.z)*bodyLength(j,sea)*.36;
        for(int k=0;k<3;k++) {
            vec2 gap=nose-other.xy+behind*float(k);
            float d=max(.01,length(gap));
            float m=max(0.,1.-d/(.24*(len+bodyLength(j,sea))));
            wish+=gap*(1.78*m/d)*avoidance;
        }
        vec2 gap=pos-other.xy;
        float d=max(.01,length(gap));
        float m=max(0.,1.-d/(.23*(len+bodyLength(j,sea))));
        avoid+=gap*(m*(70.+200.*m)/d);
    }
    vec2 probe=rel+forward*(.53*len);
    if(sea) {
        float d=max(.1,length(probe));
        wish-=probe*(max(0.,d-211.)/(24.*d))*avoidance;
    } else {
        wish+=(clamp(probe,vec2(-233.,-179.),vec2(233.,215.))-probe)*avoidance/26.;
    }
    float angle=atan(dot(wish,normalTo(forward)),dot(wish,forward));
    float limit=hunting ? 2.85 : 1.8;
    float yawRate=mix(motion.y,clamp(angle*(hunting ? 3.6 : 2.5),-limit,limit),1.-exp(-7.*dt));
    float heading=f.z+dt*yawRate;
    float speed=mix(f.w,hunting ? cruise : max(28.,cruise*(1.-.34*min(abs(angle)*.5,1.))),1.-exp(-(hunting ? 6. : 3.8)*dt));
    pos+=dt*(speed*axis(heading)+avoid*avoidance);
    vec2 offset=pos-basin(sea);
    if(sea)pos=basin(sea)+offset/max(1.,length(offset)/226.);
    else pos=clamp(pos,vec2(247.,226.),vec2(729.,650.));
    float glide=.5+.5*sin(1.85*phase+sin(.53*phase));
    float effort=clamp((speed-44.)/77.+.31*abs(yawRate),0.,1.);
    motion.x=mod(motion.x+dt*Tau*((sea ? .67 : .86)+.49*glide+.72*effort),Tau);
    motion.y=yawRate;
    motion.z=mix(motion.z,hunting ? .10 : .45+.29*sin(.66*phase),1.-exp(-2.*dt));
    motion.w=.38+.45*glide+.48*effort;
    return vec4(pos,mod(heading,Tau),speed);
}

void main() {
    int row=int(gl_WorkGroupID.x);
    uint bit=1u<<row;
    if((inputState.visible&bit)==0u)return;
    int i=int(gl_LocalInvocationID.x);
    bool sea=(inputState.saltwater&bit)!=0u;
    bool init=(inputState.reset&bit)!=0u;
    bool power=(inputState.powered&bit)!=0u;
    bool working=(inputState.working&bit)!=0u;
    float stamp=float(inputState.tick&1048575);
    float seed=mod(float(row)*2.39996+(sea ? 3.57 : 3.49),Tau);
    vec4 h=init ? vec4(stamp,seed,-1.,0.) : imageLoad(tanks,ivec2(0,row));
    // The idle time of a hidden map must never turn into a catch-up loop.
    float elapsed=min(mod(stamp-h.x+1048576.,1048576.),12.)/60.;
    int steps=clamp(int(ceil(elapsed*30.)),1,6);
    float dt=elapsed/float(steps);
    // Loss of power, a completed order or a new order can only affect
    // the next portion. A portion already on the water belongs to the fish.
    float cycle=h.z;
    float cooldown=init ? 0. : max(0.,imageLoad(tanks,ivec2(28,row)).x-elapsed);
    if(!working || (inputState.beginOrder&bit)!=0u)cooldown=0.;
    bool start=power && working && cycle<0. && cooldown<=0.;
    if(start) {
        cycle=0.;
        cooldown=19.;
    }
    bool feeding=cycle>=0.;
    bool fish=i<fishCount(sea);
    bool grain=i<pelletCount(sea);
    vec4 motion=vec4(0.);
    if(fish) {
        school[i]=init ? spawnFish(i,sea,seed) : imageLoad(tanks,ivec2(1+i,row));
        motion=init ? vec4(2.*float(i),0.,.45,.7) : imageLoad(tanks,ivec2(7+i,row));
    }
    if(grain && feeding) {
        vec4 food;
        if(start) {
            float radius=sqrt((float(i)+.5)/float(pelletCount(sea)));
            vec2 aim=axis(2.4*float(i)+h.y*.61)*radius;
            vec2 pos=basin(sea)+vec2(-22.,24.)+aim*vec2(sea ? 165. : 193.,154.);
            food=vec4(pos,-splashTime(i),-1.);
        } else food=imageLoad(tanks,ivec2(13+i,row));
        pellets[i]=food;
    }
    barrier();
    for(int step=0;step<steps;step++) {
        h.y+=dt;
        if(feeding) {
            cycle+=dt;
            if(i==0)assignTargets(sea);
        }
        barrier();
        vec4 nextFish;
        if(fish)nextFish=steer(i,sea,h.y,dt,seed,feeding ? targets[i] : -1,motion);
        barrier();
        if(fish)school[i]=nextFish;
        barrier();
        if(grain && feeding) {
            vec4 food=pellets[i];
            food.z=cycle-splashTime(i);
            if(food.w>=0.)food.w+=dt;
            else if(food.z>=0.) {
                food.xy+=dt*vec2(sea ? -5. : 2.,sea ? -3. : 6.)*cos(food.z*.44);
                for(int j=0;j<fishCount(sea);j++) {
                    if(distance(food.xy,mouth(j,sea))<BiteRadius) {
                        food.w=0.;
                        break;
                    }
                }
            }
            pellets[i]=food;
        }
        barrier();
    }
    if(i==0) {
        if(feeding) {
            float youngest=pellets[0].w;
            for(int k=1;k<pelletCount(sea);k++)youngest=min(youngest,pellets[k].w);
            if(youngest>=RippleDuration) {
                cycle=-1.;
                cooldown=max(1.5,cooldown);
            }
        }
        imageStore(tanks,ivec2(28,row),vec4(cooldown,0.,0.,0.));
        imageStore(tanks,ivec2(0,row),vec4(stamp,mod(h.y,4096.),cycle,power ? 1. : 0.));
    }
    if(fish) {
        imageStore(tanks,ivec2(1+i,row),school[i]);
        imageStore(tanks,ivec2(7+i,row),motion);
    }
    if(grain && feeding)imageStore(tanks,ivec2(13+i,row),pellets[i]);
}
