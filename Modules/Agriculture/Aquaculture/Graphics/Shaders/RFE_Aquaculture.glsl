// Coordinates in the original 887-unit artwork, with +Y pointing south.
const float Tau = 6.28318530718;
const float BiteRadius = 10.;
const float RippleDuration = .84;
vec2 axis(float a) { return vec2(cos(a),sin(a)); }
vec2 normalTo(vec2 d) { return vec2(-d.y,d.x); }
vec2 basin(bool sea) { return sea ? vec2(444.,423.) : vec2(486.,432.); }

float bodyLength(int i,bool sea) {
    const float sizes[6]=float[6](148.,137.,143.,153.,117.,126.);
    return sea ? 175.+12.*float(i) : sizes[i];
}
int fishCount(bool sea) { return sea ? 3 : 6; }
int pelletCount(bool sea) { return sea ? 15 : 10; }
float splashTime(int i) { return .62+.075*float(i)+.15*fract(.618*float(i)); }
float spin(int i,bool sea) { return (sea || i>=4) ? 1. : -1.; }
