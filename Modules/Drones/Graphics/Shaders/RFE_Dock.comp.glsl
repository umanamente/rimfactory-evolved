#version 450
// One invocation per changed, visible station. Texel 0 holds the count,
// opening and closing times and last observed launch ID. Following texels
// hold the start and end of each simultaneous landing at the hatch.
layout(local_size_x=1,local_size_y=1,local_size_z=1) in;
layout(set=0,binding=0,rgba32f) uniform image2D dock;
layout(push_constant) uniform Snapshot { vec4 value; } inputState;

void main() {
    float now=inputState.value.x;
    int count=clamp(int(inputState.value.y),0,5);
    float newest=inputState.value.w;
    if(inputState.value.z<0.) {
        // A save load or first sight of a station must not replay old landings.
        imageStore(dock,ivec2(0),vec4(count,-2.,-1.,newest));
        for(int i=1;i<=5;i++)imageStore(dock,ivec2(i,0),vec4(-10.));
        return;
    }
    vec4 h=imageLoad(dock,ivec2(0));
    int previous=int(h.x);
    bool launch=newest>h.w;
    int arrivals=min(count,int(inputState.value.z));
    if(count==previous && !launch && arrivals==0) {
        h.w=newest;
        imageStore(dock,ivec2(0),h);
        return;
    }
    // Consume seated drones first. Keep the actual times of ongoing landings.
    int remove=max(0,previous+arrivals-count);
    float last=-10.;
    for(int i=remove+1;i<=previous;i++) {
        vec4 ticket=imageLoad(dock,ivec2(i,0));
        if(remove>0)imageStore(dock,ivec2(i-remove,0),ticket);
        last=ticket.y;
    }

    // Refuelled modules are already seated. They neither open the lid nor
    // restart the landing of a drone already entering the building.
    int restocked=count-arrivals-(previous-remove);
    if(restocked>0) {
        for(int i=previous-remove;i>0;i--)
            imageStore(dock,ivec2(i+restocked,0),imageLoad(dock,ivec2(i,0)));
        for(int i=1;i<=restocked;i++)imageStore(dock,ivec2(i,0),vec4(-10.));
    }
    if(arrivals==0 && !launch) {
        imageStore(dock,ivec2(0),vec4(count,h.yz,newest));
        return;
    }
    if(arrivals>0) {
        last=now+.10;
        for(int i=count-arrivals+1;i<=count;i++)
            imageStore(dock,ivec2(i,0),vec4(now,last,0.,0.));
    }
    float opened=h.y;
    if(now>=h.z)opened=now-.1*(1.-smoothstep(0.,.135,now-h.z));
    // A newly spawned pawn is already over the hatch. Leave the doors open
    // until it has moved off the center of the building.
    float closeAt=max(now+.28,last+.185);
    imageStore(dock,ivec2(0),vec4(float(count),opened,closeAt,newest));
}
