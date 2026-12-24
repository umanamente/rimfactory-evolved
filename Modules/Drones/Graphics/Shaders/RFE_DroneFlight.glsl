layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _Color;         // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _FlightSteps;   // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _FlightHistory; // @default = vec4(0.0, 0.0, -1.0, -1.0)
    vec4 _Load;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _CrateSize;     // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Handoff;       // @default = vec4(-1.0, -1.0, -1.0, -1.0)
    vec4 _ItemColor;     // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _ItemColorTwo;  // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    // Newest first. Each leg stores the XZ step, traversal cost and start tick.
    vec4 _Leg0;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg1;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg2;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg3;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg4;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg5;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Leg6;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    // Current and next XZ cells. Lift stores signed event tick, step
    // progress, load height in cells and the item's angle in degrees.
    vec4 _Carrier;       // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _Lift;          // @default = vec4(0.0, 0.0, 0.0, 0.0)
    float _GameTime;
    float _ShadowAltitude;
    float _ReturnProgress; // @default = -1.0
    vec4 _Launch;        // @default = vec4(0.0, 0.0, 0.0, 0.0)
} u;
