// Seven-segment readout. Stroke coverage is in screen pixels.
float segmentDistance(vec2 p,vec2 a,vec2 b)
{
    vec2 ab=b-a;
    return length(p-a-ab*clamp(dot(p-a,ab)/dot(ab,ab),0.0,1.0));
}
float digit(vec2 p,int value)
{
    const int masks[10]=int[10](63,6,91,79,102,109,125,7,127,111);
    int b=masks[clamp(value,0,9)];
    float d=9.0;
    if ((b&1)!=0)  d=min(d,segmentDistance(p,vec2(-.20,-.46),vec2(.20,-.46)));
    if ((b&2)!=0)  d=min(d,segmentDistance(p,vec2(.27,-.39),vec2(.27,-.07)));
    if ((b&4)!=0)  d=min(d,segmentDistance(p,vec2(.27,.07),vec2(.27,.39)));
    if ((b&8)!=0)  d=min(d,segmentDistance(p,vec2(-.20,.46),vec2(.20,.46)));
    if ((b&16)!=0) d=min(d,segmentDistance(p,vec2(-.27,.07),vec2(-.27,.39)));
    if ((b&32)!=0) d=min(d,segmentDistance(p,vec2(-.27,-.39),vec2(-.27,-.07)));
    if ((b&64)!=0) d=min(d,segmentDistance(p,vec2(-.20,0),vec2(.20,0)));
    return d;
}
float readout(vec2 p,float progress,float px)
{
    int n=progress>=1.0 ? 100 : min(99,int(floor(progress*100.0+0.0001)));
    int count=n>=100 ? 3 : (n>=10 ? 2 : 1);
    float h=mix(.155,.083,smoothstep(60.0,160.0,1.0/px));
    vec2 q=(p-vec2(.5,.883))/h;
    q.x-=float(count-1)*.425-.50;
    float d=digit(q,n%10);
    if(count>=2)d=min(d,digit(q+vec2(.85,0),n/10%10));
    if(count==3)d=min(d,digit(q+vec2(1.70,0),1));
    q.x-=1.02;
    d=min(d,segmentDistance(q,vec2(-.29,.42),vec2(.29,-.42)));
    d=min(d,abs(length(q-vec2(-.22,-.275))-.123));
    d=min(d,abs(length(q-vec2(.22,.275))-.123));
    float aa=.57*px/h;
    float stroke=max(.057,.59*px/h);
    return 1.0-smoothstep(stroke-aa,stroke+aa,d);
}

void main()
{
    vec2 p=vUv*screen._MainTex_ST.zw+screen._MainTex_ST.xy;
    vec2 pix=fwidth(p);
    float px=max(pix.x,pix.y);
    float small=1.0-smoothstep(58.0,130.0,1.0/px);
    float numbers=screen._Numbers*smoothstep(43.0,48.0,1.0/px);
    float level=clamp(screen._Progress,0.0,1.0);
    // Reserve a separate band for the number when an icon occupies its full square.
    float tall=screen._Tall;
    float scale=mix(.936,mix(.860,.740-.052*small,numbers),tall);
    float centerY=.5-numbers*mix(mix(.055,.084,small),.080+.022*small,tall);
    if(screen._Compact>.5 && tall<.5){scale=1.18; centerY=.417;}
    float aspect=max(screen._Aspect,0.01);
    // Work in units of glass height. Only the sampled recipe moves.
    // The mesh, rounded aperture, graticule and readout remain fixed.
    vec2 extent=vec2(aspect,1.);
    vec2 anchor=vec2(.5,centerY)*extent;
    float t=clamp(screen._Exit.z,0.,1.);
    if(t>0.0){
        // The icon sits above the readout. Its center varies with zoom and icon shape.
        vec2 direction=screen._Exit.xy-anchor;
        float finalScale=min(scale,screen._Exit.w);
        vec2 room=mix(anchor,extent-anchor,step(vec2(0.),direction));
        // Stop once the trailing edge clears either side, including diagonal exits.
        vec2 reach=(room+finalScale*.5)/max(abs(direction),vec2(.00001));
        anchor+=direction*min(reach.x,reach.y)*(t*(.76+.24*t));
        scale=mix(scale,finalScale,smoothstep(0.,.83,t));
    }
    vec2 uv=(p*extent-anchor)/scale+.5;
    dx=dFdx(uv);
    dy=dFdy(uv);
    float size=max(fwidth(uv).x,fwidth(uv).y);
    float texel=1.0/float(textureSize(_MainTex,0).x);

    vec2 center=abs(p-.5);
    vec2 delta=center-vec2(.447);
    float box=length(max(delta,vec2(0)))+min(max(delta.x,delta.y),0.0)-.048;
    float border=1.0-smoothstep(-px*.7,px*.7,box);
    if(border<=0.0)discard;
    if(screen._Backdrop>.5)
    {
        outColor=vec4(mix(vec3(.012,.035,.076),vec3(.034,.083,.16),
            1.0-smoothstep(.0,.70,length(p-vec2(.4,.4))))*mix(1.,.28,step(1.5,screen._Backdrop)),border);
        return;
    }

    vec3 glass=blackPoint*(1.20-.58*dot(center,center));
    float large=1.0-small;
    vec2 grid=abs(fract((p-.5)*12.0+.5)-.5)/12.0;
    float lines=1.0-smoothstep(0.,px,min(grid.x,grid.y));
    glass+=phosphor*(.078*gridStrength*lines*large);
    float rim=1.0-smoothstep(.002,.003+px,abs(box+.011));
    glass+=phosphor*rim*mix(.27,.10,small);
    vec2 a=abs(center-vec2(.432));
    float marks=(1.0-smoothstep(.002,.003+px,min(a.x,a.y)))*
        (1.0-smoothstep(.025,.028+px,max(a.x,a.y)));
    glass+=phosphor*marks*.55*large;

    vec4 src=sampleIcon(uv);
    float aperture=1.0-smoothstep(-.024-px,-.024,box);
    if(t>0. && numbers>0.0){
        // The readout sits on top of a dark backing while the image passes below it.
        vec2 q=abs((p-vec2(.5,.883))*extent);
        vec2 band=vec2(.178,.057)*mix(1.85,1.,smoothstep(60.,160.,1./px));
        aperture*=smoothstep(-.006,.025,max(q.x-band.x,q.y-band.y));
    }
    vec3 full=mix(glass,src.rgb,src.a*aperture*(1.-screen._Departed));
    // Integrate the boundary across one display pixel; handle endpoints exactly.
    float span=mix(.884,scale,tall)/aspect;
    if(screen._Compact>.5 && tall<.5)span=scale*.86/aspect;
    float x=.5+span*(level-.5);
    float reveal=level<=0.0 ? 0.0 : (level>=1.0 ? 1.0 : clamp(.5+(x-p.x)/pix.x,0.0,1.0));
    vec3 color=full;
    if(reveal<1.0)
    {
        float r=max(.69*size,max(.0038,mix(.52,.366,tall)*texel));
        float fine=trace(uv,r);
        float bloom=trace(uv,max(2.8*r,.014));
        float core=smoothstep(.034,.32,fine);
        float halo=smoothstep(.057,.85,bloom);
        vec3 wire=glass + phosphor*(.79*core+.22*halo+.16*fine);
        wire+=vec3(.51,.64,.68)*smoothstep(.32,.92,fine)*.82;
        color=mix(wire,full,reveal);
    }

    if(level>0.0 && level<1.0 && screen._Beam>0.0)
    {
        float d=abs(p.x-x);
        float beam=1.0-smoothstep(.001,.001+pix.x,d);
        float aura=exp(-d*79.0);
        float ends=smoothstep(.065,.097,p.y)*(1.0-smoothstep(.77,.806,p.y-.10*(1.-numbers)));
        float band=ends*screen._Beam;
        color+=band*(phosphor*.52*aura+beam*mix(phosphor,vec3(1),.83));
    }
    if(numbers>0.0 && p.y>.757)
    {
        float ink=readout(vec2((p.x-.5)*aspect+.5,p.y),level,px)*numbers;
        color=mix(color,mix(phosphor,vec3(1),.68),ink);
    }
    outColor=vec4(color,border);
}
