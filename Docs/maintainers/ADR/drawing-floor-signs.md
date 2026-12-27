# Drawing 21 floor signs for a single cell

<!-- summary: The 21 floor signs of the mod: how their shapes were chosen so that they stay readable from far away. -->

We started by putting all the floor signs on a patch of concrete and a patch of steel. The arrows had to be easy to follow along a corridor. A workshop sign had to remain recognisable on its own, even when a player zoomed out far enough to see the whole building.

<!-- decision-figure: sign-style0.png -->

![Solid painted symbols over concrete and steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-style0.png?raw=true)
![Each symbol on a separate factory plate](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-style1.png?raw=true)
![Bright outlines with the floor visible through the centres](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-style2.png?raw=true)

*The three original studies. Each row of signs is repeated on a second surface. Open a drawing to inspect the edges at the original size.*

We tried painting the symbol directly on the floor, putting it on a solid plate and drawing its outline in light. The plates gave us a predictable background, but a row of them covered much of the floor. The outlines left plenty of the surface visible. The narrow strokes were the first parts to disappear at a distance.

We kept the painted version. We compared each of its 21 symbols with the corresponding Revived sign, then took four of the drawings out for another round.

<!-- decision-figure: sign-choice0.png -->

![The original sketches and four alternatives each for power, weapons, prison and barbed wire](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-choice0.png?raw=true)

*The first column in each set is the initial painted sketch. The four alternatives came afterwards. The frame marks the design we kept.*

For power we tried a lightning bolt in a ring, a high-voltage symbol, a battery and a plug. We kept the ring around the bolt. For the prison we added a lock to the door. A plain set of bars had very little to distinguish it from a grille.

For weapons we tried a rifle, a pistol, crossed swords and a shield. We went back to the circular sight from the first sheet. We also kept the first barbed wire drawing with two strands. At the scale of a floor tile the extra turns of wire in the other versions were difficult to separate.

We drew the final shapes as SVGs and exported each one to a transparent 128 × 128 PNG. We kept the spelling and capitalisation of the existing filenames and the names of the building definitions. That let us replace the art without changing the sign a player had already placed.

The ring on the power sign is drawn twice from the same curve. We used a dark stroke 16 units wide, then a green one 9 units wide on top of it. To change the gap beside the lightning bolt we can move the end of the curve once. The dark border follows it on both sides.

We made the exporter read the list of signs from the game definitions. Each texture path has to match exactly one drawing, down to the capital letters. The exporter can also render the whole set in memory and compare it with the PNGs in the mod. That catches an easy mistake to miss in a review, when the drawing has changed and the game still has the previous picture.

<!-- decision-figure: mark-Power.svg -->

![The selected set of 21 editable floor signs](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mark-Power.svg?raw=true)

*The finished vector drawings. Choose a sign to see it at three sizes or rotate it through the four directions used on the map. The small previews use the same drawing.*

A sign also appears twice in the construction menu. The large button shows the current choice. Expanding it shows an entry for every design. The dropdown could use the construction material as its icon, which told us little about which sign we were about to place.

We set the group to use the placed object’s picture. On the main button the lower edge of the drawing overlapped long labels when they wrapped onto another line. We reduced the button image to 65% and moved it up by 21% of the button height. We left the size on the floor alone.

<!-- decision-figure: sign-map.png -->

![All 21 signs in the test room](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-map.png?raw=true)
![The same signs with four different rotations across the room](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-turn.png?raw=true)
![The expanded construction menu in English](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-menu.png?raw=true)
![The power sign selected as the main build button](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-power.png?raw=true)
![The last choice with the longer barbed wire label](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/sign-wire.png?raw=true)

*The map and construction menu reopened in the English test build. We checked the image on the button for each of the 21 choices.*

We later went back to the [history of the drawings](checking-the-licenses.md). The [old Photoshop file](https://github.com/zymex22/Project-RimFactory-Revived/blob/6c73ba2791a5d12075d94696f4019ea1c411327f/Textures/Misc/xFloorLamp.psd) contained illustrations that matched [Settings Gears by Magnific](https://www.flaticon.com/free-icon/settings-gears_60473) and [Green Energy by Good Ware](https://www.flaticon.com/free-icon/green-energy_607303). The illustrated signs in Revived had been part of our comparison, so we kept those credits with the new set.

The old gear sign had three gears. The new one has a single gear with a large hole in the centre. We checked the exported shapes against the selected sketches and checked that none of the SVGs contained an embedded bitmap. The small differences we saw at the edges came from smoothing the same curves in the browser and in the exporter.
