layout(set=2,binding=0) uniform MaterialUniforms {
    vec4 _RFETransitTick;
    vec4 _PickupStart;  // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _PickupSource; // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _PickupShape;  // @default = vec4(0.0,0.0,0.0,0.0)
    vec4 _PickupTint;   // @default = vec4(1.0,1.0,1.0,1.0)
    // Output direction, belt cargo size and mode (0 hopper, 1 harvest, 2 pending delivery).
    vec4 _FieldExit;    // @default = vec4(0.0,0.0,0.0,0.0)
    // Offset from the belt's center, unused, size on the belt.
    vec4 _BeltCargo;    // @default = vec4(0.0,0.0,0.0,0.0)
} u;
