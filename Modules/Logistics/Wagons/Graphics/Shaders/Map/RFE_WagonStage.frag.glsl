#version 450
layout(location = 0) in vec2 place;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms {
    vec4 _Frame; // @default = vec4(4.0, 3.0, 0.0, 0.01)
    vec4 _Plate; // @default = vec4(1.2, 0.0, 0.5, 0.0)
    vec4 _Body; // @default = vec4(0.45, 0.92, 0.0, 0.0)
    vec4 _Light; // @default = vec4(0.36, 0.82, 0.96, 1.0)
} stage;
// The backdrop of the wagon window. A plate turns with the wagon. The ring around it stands still
// and shows how full the battery is. It starts at the top and runs clockwise.
//   _Frame: width and height in cells, height of the plate centre, cells per pixel
//   _Plate: radius, angle, share of the charge, charging
//   _Body: half width and half length of the wagon, time
const float pitchSin=.6594,pitchCos=.7518,turn=6.2831853;
float band(float x,float a,float b,float e){return smoothstep(a-e,a+e,x)*(1.-smoothstep(b-e,b+e,x));}
// Distance along the circle to the nearest of n equal marks.
float mark(float angle,float n,float r){return abs(fract(angle/turn*n+.5)-.5)*turn/n*r;}
void main(){
    vec2 at=(place-.5)*stage._Frame.xy+vec2(0.,stage._Frame.z);
    vec2 px=abs(fract(at/stage._Frame.w/26.+.5)-.5)*26.;
    vec3 color=mix(vec3(.067,.106,.129),vec3(.090,.141,.169),1.-smoothstep(.3,.9,min(px.x,px.y)));
    float R=stage._Plate.x;
    // The camera looks down at an angle, so the plate is an ellipse on the picture.
    vec2 q=vec2(at.x,at.y/pitchSin)/R;
    float r=length(q),e=max(fwidth(r),.002),a=atan(q.y,q.x);
    float s=sin(stage._Plate.y),c=cos(stage._Plate.y);
    vec2 l=vec2(q.x*c-q.y*s,q.x*s+q.y*c);
    float b=atan(l.y,l.x);
    vec3 light=stage._Light.rgb;

    float w=fract((turn*.25-a)/turn),n=72.,f=abs(fract(w*n)-.5)*2.,level=stage._Plate.z;
    float cell=band(r,1.12,1.2,e)*(1.-smoothstep(.5,.62,f));
    float on=step((floor(w*n)+.5)/n,level);
    float run=stage._Plate.w*exp(-fract(stage._Body.z*.45-w/max(level,.05))*7.)*on;
    color=mix(color,mix(vec3(.17,.24,.27),light*(.8+.5*run),on),cell);
    color+=light*on*exp(-pow((r-1.16)*13.,2.))*(.13+.3*run)*(1.-cell);

    // The front edge of the plate.
    if(abs(at.x)<R){
        float edge=-sqrt(R*R-at.x*at.x),t=(edge*pitchSin-at.y)/(.13*pitchCos);
        if(t>0.&&t<1.){
            vec3 side=mix(vec3(.05,.08,.095),vec3(.15,.21,.235),.5+.5*sin(atan(edge,at.x)+2.4));
            color=mix(side,vec3(.71,.52,.22),band(t,.1,.2,.02)*.55);
        }
    }

    vec3 m=mix(vec3(.125,.185,.21),vec3(.085,.13,.15),smoothstep(.1,1.,r));
    m+=.035*max(0.,dot(normalize(q+1e-4),vec2(-.6,.8)))*r;
    m*=1.-.5*(1.-smoothstep(.004,.004+e*1.5,mark(b,8.,r)))*step(.62,r);
    m*=1.-.5*(1.-smoothstep(.004,.004+e*1.5,abs(r-.62)));
    m+=vec3(.2,.55,.5)*.38*band(r,.905,.925,e);
    m+=vec3(.3,.42,.45)*.5*(1.-smoothstep(.004,.004+e,mark(b,48.,r)))*band(r,.84,.89,e);
    float stripes=step(.5,fract(b/turn*96.));
    m=mix(m,mix(vec3(.09,.075,.05),vec3(.75,.54,.23),stripes),
        band(r,.95,.985,e)*step(abs(fract(b/turn*4.+.5)-.5),.09));
    vec2 h=abs(l)-stage._Body.xy/R;
    float shade=length(max(h+.02,0.))+min(max(h.x,h.y),0.);
    m*=1.-.62*(1.-smoothstep(-.04,.16,shade));
    outColor=vec4(mix(color,m,1.-smoothstep(1.-e,1.+e,r)),1.);
}
