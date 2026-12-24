#version 450
layout(std430,set=2,binding=2) readonly buffer _Transit { vec4 info[]; };
layout(set=2,binding=0) uniform MaterialUniforms { vec4 _RFETransitTick; } clockData;
layout(location=0) in vec3 local;
layout(location=1) flat in float tier;
layout(location=2) flat in vec4 tint;
layout(location=0) out vec4 outColor;

float stripe(float d,float width,float aa) {
    return 1.-smoothstep(width-aa,width+aa,abs(d));
}

void main() {
    float y = abs(local.y), x = fract(local.x+.5)-.5;
    float aa = max(.002,.55*fwidth(local.x)), across = max(.002,.55*fwidth(local.y));
    vec3 ink = vec3(.082,.098,.110);
    if (local.z > 0.) {
        outColor = vec4(mix(vec3(.271,.286,.294),ink,smoothstep(.55,.92,local.z)),1.)*tint;
        return;
    }
    float rib = stripe(abs(x)-.333333+(tier>2.5 ? y*.41*sign(x) : 0.),.036,aa)*stripe(y,.276,across);
    float axis = abs(x+y*.78-.038);
    float mark = tier<1.5 ? axis : tier<2.5 ? abs(axis-.067) : min(axis,abs(axis-.134));
    vec3 arrow = tier<1.5 ? vec3(.96,.76,.325) : tier<2.5 ? vec3(.98,.39,.34) : vec3(.325,.737,1.);
    vec3 rubber = mix(vec3(.161,.18,.196),vec3(.231,.255,.271),rib);
    float alpha = tier<1.5 ? .23 : tier<2.5 ? .32 : .25;
    rubber = mix(rubber,arrow,alpha*stripe(mark,.036,aa)*stripe(y,.125,across));
    vec3 metal = mix(vec3(.45,.47,.47),vec3(.702,.706,.663),smoothstep(.355,.387,y));
    vec3 rail = mix(ink,metal,stripe(y-.366,.027,across));
    outColor = vec4(mix(rail,rubber,stripe(y,.303,across)),1.)*tint;
}
