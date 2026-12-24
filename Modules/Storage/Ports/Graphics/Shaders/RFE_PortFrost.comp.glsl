#version 450
// One group builds a cached mask. Each lane first scans a source row, then paints a column.
layout(local_size_x=128) in;
layout(set=0,binding=0) uniform sampler2D sourceArt;
layout(set=0,binding=1,rgba8) writeonly uniform image2D ice;
shared uint gaps[128*6];
shared int leftEdge, rightEdge, bottomEdge, topEdge;

float grainAt(uvec2 pixel) {
    uint k = pixel.x*7919u+pixel.y*671481u+3113u;
    k = (k^(k>>16))*0x7feb352du;
    k = (k^(k>>15))*0x846ca68bu;
    return float((k^(k>>16))&65535u)/65535.;
}

float noiseAt(vec2 point) {
    uvec2 i = uvec2(point);
    vec2 f = smoothstep(vec2(0.),vec2(1.),fract(point));
    return mix(mix(grainAt(i),grainAt(i+uvec2(1,0)),f.x),
               mix(grainAt(i+uvec2(0,1)),grainAt(i+uvec2(1,1)),f.x),f.y);
}

void readRow(int y, ivec2 size) {
    int first = size.x, last = -1;
    // Two transparent sentinel words let the edge search cross word boundaries.
    gaps[y*6] = gaps[y*6+5] = ~0u;
    for (int block = 0; block < 4; ++block) {
        uint empty = ~0u;
        for (int bit = 0; bit < 32; ++bit) {
            int x = block*32+bit;
            if (x >= size.x) break;
            // Frost coordinates start at the bottom, Vulkan texture coordinates at the top.
            if (texelFetch(sourceArt,ivec2(x,size.y-1-y),0).a < 100./255.) continue;
            empty &= ~(1u<<bit);
            first = min(first,x);
            last = x;
        }
        gaps[y*6+block+1] = empty;
    }
    if (last >= 0) {
        atomicMin(leftEdge,first);
        atomicMax(rightEdge,last);
        atomicMin(bottomEdge,y);
        atomicMax(topEdge,y);
    }
}

int nearestGap(int x, int y) {
    int word = 6*y+1+(x>>5);
    int bit = x&31;
    uint row = gaps[word];
    uint lo = row << (31-bit);
    uint hi = row >> bit;
    if (bit < 31) lo |= gaps[word-1] >> (bit+1);
    if (bit > 0) hi |= gaps[word+1] << (32-bit);
    return min(31-findMSB(lo),findLSB(hi|0x80000000u));
}

float rimDistance(int x, int y, ivec2 size) {
    // At most 22 texels affect the frost on a 128-wide sprite.
    float best = min(float(min(y+1,size.y-y)),ceil(.16*float(size.x))+1.);
    for (int dy=0; float(dy)<best; ++dy) {
        int dx = nearestGap(x,y-dy);
        if (dy>0) dx = min(dx,nearestGap(x,y+dy));
        best = min(best,float(max(dx,dy))+.414*float(min(dx,dy)));
    }
    return (best-.5)/float(size.x);
}

vec4 frost(int x, int y, ivec2 size, float alpha) {
    vec2 uv = vec2(x-leftEdge,y-bottomEdge)/vec2(rightEdge-leftEdge+1,topEdge-bottomEdge+1);
    float side = abs(2.*uv.x-1.);
    float d = rimDistance(x,y,size);
    float grain = grainAt(uvec2(x,y));
    float broken = .45*noiseAt(uv*vec2(8,6)+1.)+.30*noiseAt(uv*vec2(22,19))+.25*grain;
    float coverage = min(1.,smoothstep(0.,1.,(uv.y-.38)*2.4)+.5*smoothstep(0.,1.,(side-.68)*4.));
    float depth = (.017+.124*smoothstep(0.,1.,(broken-.23)*2.3))*coverage;
    float crust = smoothstep(0.,1.,(depth-d+.019)*31.);
    float glaze = smoothstep(0.,1.,(.14-d)*6.)*coverage;
    float a = (crust*(.58+.38*grain)+.23*glaze)*(.44+.56*smoothstep(0.,1.,d*65.));
    a += .1*smoothstep(0.,1.,(.38-uv.y)*2.6);
    float shine = min(1.,.14+crust*.60+grain*.34);
    return floor(vec4(.31+.63*shine,.8+.19*shine,1.,min(a,1.)*alpha)*255.)/255.;
}

void main() {
    ivec2 size = imageSize(ice);
    int lane = int(gl_LocalInvocationID.x);
    if (lane == 0) {
        leftEdge = size.x;
        rightEdge = -1;
        bottomEdge = size.y;
        topEdge = -1;
    }
    barrier();
    if (lane < size.y) readRow(lane,size);
    barrier();
    if (lane >= size.x) return;
    for (int y=0; y<size.y; ++y) {
        ivec2 p = ivec2(lane,size.y-1-y);
        float a = texelFetch(sourceArt,p,0).a;
        imageStore(ice,p,a < 100./255. ? vec4(0.) : frost(lane,y,size,a));
    }
}
