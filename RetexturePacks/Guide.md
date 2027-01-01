# Guide for retexture packs

A pack can be one picture. Every pack needs an icon, and all sections after that are optional.

- [Replace a picture](#replace-a-picture)
- [Add an icon](#add-an-icon)
- [Add layers without a shader](#add-layers-without-a-shader)
- [Hide parts of a machine](#hide-parts-of-a-machine)
- [Move the arms of an animal station](#move-the-arms-of-an-animal-station)
- [Draw a wagon with sides](#draw-a-wagon-with-sides)
- [Use other fonts](#use-other-fonts)
- [Replace a shader](#replace-a-shader)
- [Find out why a file is not used](#find-out-why-a-file-is-not-used)

## Replace a picture

[Create the pack](README.md#make-a-pack) with [Pack Studio](https://github.com/umanamente/rfe-pack-studio). A pack has one folder per machine, with only the files that you change:

```text
MyPack/
  About/About.xml
  About/ModIcon.png        the icon of the pack
  Defs/Pack.xml
  Skin/
    Fonts/                 your own fonts
    Machines/
      Recycler/            one machine
        smart_recycler.png a picture of the mod that you replace
        Blade.png          a picture of your own for a layer
        Machine.xml        layers and hidden parts
```

The original pictures are in the folder `Textures` of the mod. Save your picture under the same name. These rules apply:

- Keep the proportions. The size may be different, for example twice as large.
- If a machine has pictures that end in `_north`, `_east`, `_south` and `_west`, draw all of them. They change only together.
- Draw the light from the north west and a dark outline to match the game.
- A folder whose name ends in `Parts` holds pictures that several machines share.
- The items that machines are built from, such as the robotic arm, and fish food have folders too. Layers do not work on them. `TablePart_*.png` shows the same item on the display of the robotic machining table, which is dark, so give it a light edge.

## Add an icon

The icon shows your pack in the mod list of the game and on our website. Save it as `About/ModIcon.png`: a PNG picture of 128 × 128 pixels, best with a transparent ground. It is often shown only 32 pixels wide, so choose a simple picture. The [Pack Studio](https://github.com/umanamente/rfe-pack-studio) makes the file from any picture: open the pack and select **Add an icon**.

## Add layers without a shader

`Machine.xml` draws pictures and texts over the machine. They can follow the progress of a job. This file shows the product, a bar and the percentage while the machine works, and a wheel that turns:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Machine>
  <hide>animation</hide>
  <layers>
    <picture>
      <source>Wheel</source>
      <area>30 30 40 40</area>
      <rotate>{turn}*3.6</rotate>
      <when>working</when>
    </picture>
    <picture>
      <source>{product}</source>
      <area>10 80 12 12</area>
      <when>working</when>
    </picture>
    <picture>
      <area>25 90 40 3</area>
      <color>#ffb84a</color>
      <visible>0 0 {progress} 100</visible>
      <when>working</when>
    </picture>
    <text>
      <text>{progress}%</text>
      <area>25 80 40 9</area>
      <font>VT323</font>
      <when>working</when>
    </text>
  </layers>
</Machine>
```

The first layer is at the bottom. Up to 10 layers can show at the same time.

### Properties

| Property | Layer | Default | Meaning |
|---|---|---|---|
| `source` | picture |  | A PNG file next to Machine.xml, or a picture of the game such as {product}. Without it the layer is a plain rectangle. |
| `text` | text |  | The text. It may hold up to two values, for example {progress}%. |
| `area` | picture, text | `0 0 100 100` | Position and size in percent of the machine picture. Values are possible, for example 20 80 {progress}*0.6 5. |
| `rotate` | picture, text | `0` | Clockwise turn in degrees around the middle of the area. |
| `fit` | picture | `contain` | How the picture fills the area: contain keeps its proportions, stretch does not. trim is contain without the empty edge of the picture of an item. |
| `visible` | picture | `0 0 100 100` | The visible part of the area in percent. 0 0 {progress} 100 makes a bar that grows to the right. |
| `mask` | picture |  | A PNG file in shades of gray for a shape that fills up. Dark parts appear first, white parts last. |
| `reveal` | picture | `100` | How much of the mask is shown, 0 to 100, for example {progress}. |
| `font` | text | `Rubik` | The name of a supplied font or of a font file in the Fonts folder of the pack. |
| `align` | text | `center` | Where a text that is shorter than the area stands. |
| `color` | picture, text | `#ffffff` | The color of a text or rectangle. A picture is tinted with it. |
| `opacity` | picture, text | `100` | 0 is invisible, 100 is solid. |
| `when` | picture, text | `idle working problem` | The states of the machine in which the layer is shown. |
| `side` | picture, text | `north east south` | The sides of the machine on which the layer is shown. The west side mirrors the position of the east side. |

`when` accepts `idle`, `working`, `problem`, `broken` and `off`. Write several states with spaces between them.

### Values

| Value | Meaning |
|---|---|
| `{progress}` | How much of the current job is done, 0 to 100. |
| `{timeleft}` | Seconds until the job is done, at the normal speed of the game. |
| `{charge}` | How full the battery is, 0 to 100. |
| `{stored}` | Energy in the battery, in watt days. |
| `{capacity}` | Energy that a full battery holds, in watt days. |
| `{product}` | The picture of the item that the machine makes. |
| `{turn}` | Rises from 0 to 100 in each second of work and starts again. {turn}*3.6 is one turn per second. |
| `{swing}` | Goes from 0 to 100 and back in each two seconds of work. |

A machine offers only the values that it has: batteries offer `{charge}`, `{stored}` and `{capacity}`, machines with jobs offer the others.

In a number, use one value with factors and sums, for example `100-{progress}` or `{swing}*0.4+20`. The parts of `<area>` and `<visible>` may use different values, but the left edge and the width must use the same one. `{turn}` and `{swing}` work only in numbers, not in a text.

Two examples from our own pack:

- **A cutter** with 7 teeth looks the same after a seventh of a turn. `<rotate>{turn}*0.5143</rotate>` turns it by one tooth per second without a jump.
- **A print head** moves to and fro while it rises: `<area>20+{swing}*0.47 64-{progress}*0.37 12 12</area>`.

## Hide parts of a machine

`<hide>` switches off something that the mod draws over the picture. Write several names with spaces between them.

| Part | Machines | What disappears |
|---|---|---|
| `animation` | Drills, furnaces, cookers, fish farms and other machines with moving parts | All moving parts and lamps |
| `screen` | S.A.L. machines and assemblers | The screen with the product and the progress |
| `signal` | Assemblers | The status light |
| `meter` | Batteries | The level of the charge |
| `readout` | Batteries | The number on the case |
| `glow` | Batteries | The light of a full battery |
| `arm` | `Arms` | The moving arm. A box with a sign for the route stays |
| `model` | Courier, caravan and construction wagon | The 3D model. Your flat picture drives instead |

If a machine does not have a part, the log lists the parts that it has.

## Move the arms of an animal station

The milker, the shearer and the animal harvesters send arms to the animals. If your picture has the openings in other places, write where the arms leave the case:

```xml
<Machine>
  <sockets>95 50 70</sockets>
</Machine>
```

The numbers are percent of the picture: the distance of the right openings from the left edge, then the heights of the upper and the lower openings from the top. The left side mirrors the right side. The arms lie above the picture, so end them at the edge of the case and paint the openings there.

## Draw a wagon with sides

Hide `model` and draw two square pictures from straight above, with the front of the wagon at the top:

| Picture | Content |
|---|---|
| `Courier.png` | The colors. The road around the wagon is transparent |
| `CourierHeight.png` | The heights in grey. Black is the road, white is 0.4 of a cell above it |

The caravan and the construction wagon use `Caravan` and `Platform` in place of `Courier`. The shader makes the sides from the heights and turns them with the wagon, so do not paint them. Use areas of one grey with sharp edges. Without a height picture, the whole wagon has one height.

## Use other fonts

The mod supplies `Rubik`, `Oswald`, `JetBrainsMono` and `VT323`. `VT323` has no Cyrillic letters. Other fonts need the `.rfefont` format of the mod and belong in `Skin/Fonts`. Only use a font whose license allows you to publish it.

## Replace a shader

A pack can replace the fragment stage of a shader. The originals are in the folder `Shaders` of the mod, for example `RFE_Furnace.frag.glsl`. Save the changed file under the same name.

- Keep the inputs and uniforms. The vertex stage holds the motion and cannot change.
- `#include` finds the shared files of the mod.
- An update of the mod can change a shader. Prefer layers, whose format stays compatible.

## Find out why a file is not used

The [Pack Studio](https://github.com/umanamente/rfe-pack-studio) shows your machines at work without the game and explains mistakes at once. Download it and drop the folder of your pack on `Start.cmd`. It does not show drills, belts, storage units and wagons yet.

In the game, open **Machine looks** and select the machine. While this window is open, a saved file appears on the map within a second. If a file has an error, the game keeps the original and writes the reason to the log, for example:

```text
[RimFactory] Pack "My pack", Recycler: Machine.xml, line 6: <area> needs 4 numbers: left top width height
```

Give your own pictures names that no picture of the machine uses. Otherwise the game treats the file as a replacement and checks its proportions.

Before you publish, look at the pack at every zoom level, in the dark and in each rotation. Check the [conditions for a pack](../LICENSE), section 2.1.
