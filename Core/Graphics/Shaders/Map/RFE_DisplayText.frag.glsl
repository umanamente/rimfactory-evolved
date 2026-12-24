#version 450
layout(location=0) in vec2 uv;
layout(location=1) flat in vec4 glyph;
layout(location=0) out vec4 outColor;
layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Color; // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
} u;
layout(set=2,binding=1) uniform sampler2D _MainTex;

void main() {
    // The shared GUI atlas has no mipmaps. Average the pixel footprint
    // on small screens without sampling letters next to this one.
    vec2 pixel=fwidth(uv);
    float alpha=texture(_MainTex,uv).a;
    if(pixel.y*textureSize(_MainTex,0).y>1.5) {
        for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++) {
            if(x==0 && y==0) continue;
            vec2 p=uv+vec2(x,y)*pixel/3.;
            if(all(greaterThanEqual(p,glyph.xy)) && all(lessThanEqual(p,glyph.zw)))
                alpha+=textureLod(_MainTex,p,0.).a;
        }
        alpha/=9.;
    }
    outColor=vec4(u._Color.rgb,u._Color.a*alpha);
}
