#version 450
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(location=2) in vec4 inColor; // @vertex Color required
layout(std430, set = 2, binding = 2) readonly buffer _DrillLightData
{
    vec4 data[];
};
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Color; // @color
    float _GameTime;
} u;
layout(location=0) out vec4 light;

// Match the indicator's rolling window of on ticks, including reversals.
float level(uvec4 source) {
    float duration=float(source.w>>16);
    float age=clamp((u._GameTime-float(source.z)/60.)*60.,0.,duration);
    float remaining=duration-age;
    int n=int(remaining);
    uint bits=source.w & 0x3fffu;
    float count=float(bitCount(bits & ((1u<<n)-1u)))+fract(remaining)*float((bits>>n)&1u);
    if ((source.w & 0x4000u)!=0u) count+=age;
    return smoothstep(0.,duration,count);
}

// Each node contains a native, wall-occluded RGB contribution. Subtract
// the game's immediate endpoint so unrelated lighting stays untouched.
vec3 correction(int cell, inout float weight) {
    uvec4 head=floatBitsToUint(data[cell]);
    if(head.x==0xffffffffu) return vec3(0.);
    weight+=1.;
    if(head.x==0u || head.w!=0u) return vec3(0.);
    vec3 rgb=unpackUnorm4x8(head.y).rgb;
    vec3 endpoint=rgb;
    for(uint i=head.x;i!=0u;){
        uvec4 node=floatBitsToUint(data[i]);
        vec3 color=unpackUnorm4x8(node.y).rgb;
        rgb+=color*level(node);
        if((node.w & 0x4000u)!=0u) endpoint+=color;
        i=node.x;
    }
    // Match the game's projection of bright overlapping channels. Use
    // the exact final mesh once all moving sources reach their endpoints.
    if(all(equal(rgb,endpoint))) return vec3(0.);
    rgb/=max(1.,max(rgb.r,max(rgb.g,rgb.b)));
    return rgb-unpackUnorm4x8(head.z).rgb;
}

const int stride=19; // Section.Size plus two border cells
vec3 average(vec4 sum) {
    return sum.rgb/max(1.,sum.w);
}

void main(){
    gl_Position=camera.ViewProj*push.modelMatrix*vec4(inPosition,1.);
    ivec2 origin=floatBitsToInt(data[0].xy);
    ivec2 p=ivec2(floor(inPosition.xz))-origin;
    int start=1+p.x+p.y*stride-stride-1;

    // A corner sees four cells. The centre is the mean of four corners.
    // Visit each distinct cell once, sharing its contribution and blocker
    // weight across the corners that use it.
    bool centre=fract(inPosition.x)>.25;
    int width=centre ? 3 : 2;
    vec4 bl=vec4(0.),br=bl,tl=bl,tr=bl;
    for(int y=0;y<width;y++){
        for(int x=0;x<width;x++){
            float w=0.;
            vec3 delta=correction(start+x+y*stride,w);
            vec4 v=vec4(delta,w);
            if(x<2 && y<2) bl+=v;
            if(x>0 && y<2) br+=v;
            if(x<2 && y>0) tl+=v;
            if(x>0 && y>0) tr+=v;
        }
    }
    vec3 change=average(bl);
    if(centre) change=(change+average(br)+average(tl)+average(tr))*.25;
    light=vec4(clamp(inColor.rgb+change,0.,1.),inColor.a);
}
