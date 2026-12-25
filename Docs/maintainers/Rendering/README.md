# Rendering

## Choose a method

| Content | Method | Example |
|---|---|---|
| Does not move | Map mesh | Machine body, floor, lamp |
| A few moving parts | Property block and a shader clock | Terminal chart, cooker display |
| Many identical moving copies | Instanced batch | Belts, items on belts, transfer arms |
| Image generated for one device | Compute shader | Aquaculture water, drone dock |

Static bodies cost almost nothing per frame because they are part of the section mesh. After a visible state change, mark that section dirty. Do not redraw a static body every frame to animate one small part.

## Belts and arms

[SectionLayer_Transit](../../../Modules/Logistics/Shared/Code/Rendering/SectionLayer_Transit.cs) owns the drawing of one map section.

1. A belt or arm registers a [TransitEntry](../../../Modules/Logistics/Shared/Code/Rendering/TransitEntry.cs).
2. When it changes state, the entry writes origin, route, start tick, progress, rate, size and tint.
3. [TransitBatch](../../../Modules/Logistics/Shared/Code/Rendering/TransitBatch.cs) groups records by mesh and material and uploads them only after a change.
4. Every frame the mod publishes one global clock. The vertex shader calculates the current position from the clock and record.

A moving item therefore needs no CPU update between two belts. `TransitInstance` in C# matches the block in [RFE_Transit.glsl](../../../Modules/Logistics/Shared/Graphics/Shaders/RFE_Transit.glsl), which is seven vectors of four floats. The clock wraps at 10,000 ticks and carries a wrap counter. Both sides use it, so that animation stays precise in an old colony.

The simulation finishes a belt's job, waits one tick and only then hands the stack over. The picture does not show this wait. `CargoMotion` in [TransitMotion.cs](../../../Modules/Logistics/Shared/Code/Logic/TransitMotion.cs) plans the way to the exact tick of the handoff, and the next belt continues it at the same speed. The record changes only when this goal changes:

- If the next cell will still be occupied, the stack slows down and waits a third of the way along its belt. If this is known too late, it rolls out softly and moves back slowly.
- When the cell becomes free, the stack leaves from wherever it is and arrives at the new handoff tick.
- If a handoff is late for another reason, the stack slows down just past the border instead of stopping.

`cargoTravel` in [RFE_TransitPath.glsl](../../../Modules/Logistics/Shared/Graphics/Shaders/RFE_TransitPath.glsl) repeats the same formula. Change both together.

An item texture that needs its own renderer falls back to ordinary drawing. Buffers rotate through several slots, because the GPU can still be reading the previous one. An empty item batch goes to a [TransitPool](../../../Modules/Logistics/Shared/Code/Logic/TransitPool.cs) with a byte budget and waits before another texture can reuse it.

## Drawing by another mod

A separate mod can draw arms, ports and belts itself, such as with 3D models. [MachineView](../../../Compatibility/Shared/MachineView/Code/MachineView.cs) is the only place it should use. It assigns a `MachineRenderer`, which says which machines it replaces and receives their pose in every frame: angle, reach and grip of an arm, the frame of a port transfer with the stack and the color band, the stroke of a pusher, the tilt of an item slide, the stack in a magnetic field, or the launch and arrival of drones at a small station. `PortView.DrawLights` draws the usual light and mist at another height.

A drone is a pawn, so its renderer belongs to the other mod. `MachineView.TryGetDrone` gives it the path, the last steps and the cargo of the flight.

The strip of a belt and the disc of a turntable keep their shader, because it moves them without work for the CPU. The renderer only gives them another altitude and draws the body and the stack. Underground belts stay flat.

The rest of the code can change freely. In `MachineView`, add members and raise `Version`, but do not rename or remove a member. A new method of `MachineRenderer` must be virtual and do nothing, so that an older mod still loads. Without a renderer the check costs one comparison.

`TransitMotion.Arm` repeats the arm movement of [RFE_TransitSprite.vert.glsl](../../../Modules/Logistics/Shared/Graphics/Shaders/Map/RFE_TransitSprite.vert.glsl). Change both together.

## Shaders

A `ShaderDef` names the GLSL stages. A `ShaderTypeDef` with the path `Map/<name>` exposes the shader to materials. The engine compiles GLSL 450 for its own renderer. These are not OpenGL programs, and the camera and lighting blocks come from the engine.

Uniforms in `set=2,binding=0` receive material and property block values. Textures follow from binding 1. Shared functions live in `Graphics/Shaders` without a stage suffix and are included by name.

| Clock | Use |
|---|---|
| Game ticks | Transfers and work. Pauses with the game and follows its speed |
| Real time | Interface and short warnings that must finish during a pause |

Fold large tick numbers before they reach a shader. A float loses single ticks after about 16.7 million.

[AnimationKernel](../../../Core/Graphics/Code/AnimationKernel.cs) loads a compute shader. Headless mode skips it. If loading fails, the first draw tries again and the device keeps a static appearance.

## Artwork

Edit the file in `Graphics/Art/Sources` and run its exporter. The exported PNG in `Graphics/Textures` is what the game loads. The [module guide](../Modules/README.md#graphics) lists the exporters with a check mode. Record new sources, authors and licenses in [the credits](../../../CREDITS.md) and [notices](../../../THIRD_PARTY_NOTICES.md).

The list of views to inspect after a change is in the [agent guide](../../AI/GraphicsAndShaders.md#when-the-appearance-changes) and applies to people as well.

## Reuse outside the game

The project website is planned to play these shaders in a browser. See [the decision index](../ADR/README.md). WebGL 2 has no storage buffers in vertex shaders, so instance records must become attributes or textures. A shader that depends only on its inputs and a clock is easier to move than one that reads engine buffers.

## Check the result

- Compare paused, normal and fast speed.
- Check the picture at each zoom level, in the dark and in each rotation.
- Load a save during the animation.
- Force the fallback path and confirm that the device remains visible.
- Use the [interface](../Testing/Interface.md) and [video](../Testing/Video.md) suites, then look at the images. Passing tests cannot confirm that a picture is right.
