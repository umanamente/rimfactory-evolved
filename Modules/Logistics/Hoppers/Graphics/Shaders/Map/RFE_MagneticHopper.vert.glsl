#version 450
#include "RFE_MagneticHopper.glsl"
#include "RFE_TransitPath.glsl"
layout(location=0) in vec3 inPosition; // @vertex Position required
layout(push_constant) uniform Push { mat4 modelMatrix; } push;
layout(set=0,binding=0) uniform VertexUniforms { mat4 ViewProj; } camera;
layout(location=0) out vec2 local;
layout(location=1) flat out vec2 effect;

void main() {
    // Match the split tick and epoch in TransitDisplay, even across a clock wrap.
    float age = (u._RFETransitTick.y-u._PickupStart.w)*10000.+
                (u._RFETransitTick.x-u._PickupStart.x);
    float t = clamp(u._PickupStart.y+age*u._PickupStart.z,0.,1.);
    bool field = u._FieldExit.w > 0.;
    vec2 origin = u._PickupSource.xy;
    float scale = 1.;
    if (u._BeltCargo.w > 0.) {
        // Where the belt showed the stack at the pickup tick.
        origin += u._BeltCargo.xy;
        scale = u._BeltCargo.w/max(.01,max(abs(u._PickupShape.x),u._PickupShape.y));
    }
    vec2 p = inPosition.xz;
    local = p;
    float part = inPosition.y;
    float power = smoothstep(0.,.18,t)*(1.-smoothstep(.60,1.,t));
    if (part == 0.) {
        // Coordinates of the recessed disc in the original 112-unit artwork.
        if (field) {
            // The exit moves with the building. The front rim always faces the camera.
            vec2 screen = vec2(p.x*112.,(5.-p.y*112.)/.90);
            vec2 exitDir = vec2(u._FieldExit.x,-u._FieldExit.y);
            local = vec2(dot(screen,exitDir),dot(screen,vec2(-exitDir.y,exitDir.x)));
        } else local = vec2(p.x*112.,(5.-p.y*112.)/.858);
    } else if (part < 4.) {
        float reach = length(origin);
        // A single pulse is clearer than three overlapping crests on adjacent cells.
        float wave = field ? t*1.28 : t;
        float f = reach < 1.6 ? (part == 1. ? wave/.44 : 1.) :
            field ? (t-.15*(part-1.))/.46 : (wave-.095*(part-1.))/.33;
        power = smoothstep(0.,.14,f)*(1.-smoothstep(.80,1.,f));
        f = clamp(f,0.,1.);
        vec2 dir = origin/max(.001,reach);
        float radius = mix(.46,max(.6,reach-.12),f);
        // Between tall crops the field has to be broader than on a floor.
        float width = field ? mix(.62,1.7,f) : mix(.54,1.05,f);
        p = dir*(radius+p.x*(field ? .8 : .54))+vec2(-dir.y,dir.x)*p.y*width;
        if (power == 0.) p = vec2(0.);
    } else {
        // The field travels out first. Belt cargo grows back to its native size on the way in.
        float pull = field ? smoothstep(.34,.74,t) : smoothstep(.44,.96,t);
        float release = field ? smoothstep(.77,1.,t) : 0.;
        if (u._FieldExit.w == 2.) release = .28;
        float endScale = u._FieldExit.z == 0. ? 1. :
            u._FieldExit.z/max(.01,max(abs(u._PickupShape.x),u._PickupShape.y));
        float lift = sin(3.141593*pull);
        float angle = u._PickupShape.z*quarter + .10*lift*sign(origin.x);
        float c = cos(angle), s = sin(angle);
        p = origin*(1.-pull)+u._FieldExit.xy*release+vec2(0.,.16*lift)+u._PickupSource.zw+
            mat2(c,-s,s,c)*(p*u._PickupShape.xy*mix(mix(scale,1.,pull),endScale,release));
        local = vec2(local.x+.5,.5-local.y);
    }
    effect = vec2(part,power);
    gl_Position = camera.ViewProj*push.modelMatrix*vec4(p.x,0.,p.y,1.);
}
