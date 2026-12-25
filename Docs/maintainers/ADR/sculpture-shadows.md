# Giving the Pegasus a shadow in the shape of its wings

<!-- summary: Sculptures and steles cast shadows in their own shape, and the preview for moving them shows the right piece. -->

We put the five sculptures and the three steles on a patch of concrete so we could compare them at the same camera distance. The shape of the Pegasus’s wing was clear against the ground. Its shadow looked as though it belonged to a rectangular block.

The effect was easiest to see on the splitter. The two branches leave a gap at the top of the monument. The shadow filled that gap and extended past the narrow part of the base on both sides.

<!-- decision-figure: cast-before.png -->

![The original shadows cast by the occupied cells](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-before.png?raw=true)
![The first shadows made from the outlines of the drawings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-after.png?raw=true)

*The same eight pieces on the same test map. Move the divider across the feet of the three steles to compare the two ways of drawing the shadows.*

The game knew which cells the building occupied. That was enough to draw the shadow of a straight wall. We had used a two by two footprint for both the ancient conveyor and the splitter, although their shapes above the base were very different.

We already had two images for each piece. One contained the drawing and its transparent background. The other was a mask used to apply the colour of the material. We took the outline from the transparency of the drawing. That also gave us the opening in the frame of the 3D printer and the spaces inside the figure eight.

<!-- decision-figure: cast-surface.png -->

![The small Pegasus texture used on the map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-surface.png?raw=true)
![The colour mask for the Pegasus](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-mask.png?raw=true)

*The map texture and the material mask. Red marks the part that takes the material colour. The [original illustration](thornsworth-prints.md) has more detail than the 256-pixel texture used here.*

The bases of the eight drawings meet the ground about a tenth of the way up from the bottom of the image. We used that line as the point where the shadow starts. The higher a part of the sculpture is above the line, the farther the shader moves its shadow in the direction supplied by the game.

We softened the edge more near the tip of a wing than at the base. We also kept a small area of shading directly underneath the stone. That part stays under the monument as the sun moves.

<!-- decision-figure: dust-early.png -->

![The revised silhouettes at midday](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/thornsworth/noon.png?raw=true)
![Shadows extending to the side in the evening](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-evening.png?raw=true)
![The same layout under a roof](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-roof.png?raw=true)
![All eight works from a more usual playing distance](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/thornsworth/scale.png?raw=true)

*The later lighting test. We added a roof, then removed it without advancing the clock. The image after removal matched the earlier evening capture byte for byte.*

We could now recognise the shape of a stele from its shadow. At normal zoom it was still difficult to see the layers on the Pegasus or the marks on the plan between the mechanical arms. We tried putting a larger picture next to the description in the Art tab.

<!-- decision-figure: cast-plain.png -->

![The ordinary Art tab on a large sculpture](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-plain.png?raw=true)
![The wider tab showing the Pegasus and its dedication](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-art.png?raw=true)
![The same tab for the much larger wing stele](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-stele.png?raw=true)
![The picture shown for a packed Pegasus](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-crate.png?raw=true)

*In this test the ordinary tab measured 400 by 300 pixels. The memorial version measured 694 by 304. Selecting an ordinary sculpture again restored the smaller window.*

A similar problem came up when we tried to move a sculpture. While the player was choosing a location the cursor showed the right piece. After the click, several installation plans looked like ordinary statues. Each plan had picked a drawing from the general set of large sculptures.

<!-- decision-figure: cast-generic.png -->

![Generic outlines on the installation plans before the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-generic.png?raw=true)
![The five plans using the individual drawings, with the ordinary sculpture unchanged](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-plan.png?raw=true)

*Originals above, installation plans below. The sixth sculpture is an ordinary one that we left in the test as a control.*

We used the [record of the individual sculpture](one-of-each.md) to find the right drawing for each plan. We kept the game’s usual outline shader and colour and supplied the texture, size and offset of that piece. The sixth plan kept its ordinary outline. The same check worked when some of the originals were already in crates.

<!-- decision-figure: cast-mixed.png -->

![Three of the five memorials in crates above their installation plans](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-mixed.png?raw=true)
![The same row after installation, with the ordinary sculpture on the right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-installed.png?raw=true)

*We reloaded the test map with the plans in place. The printer, the conveyor and the other designs kept their own outlines through installation.*
