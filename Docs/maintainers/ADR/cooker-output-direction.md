# Showing where a cooker sends the meal

<!-- summary: A finished meal slides off the screen of an auto-cooker towards the cell or port that takes it. -->

While a cooker is working, its screen shows an outline of the meal on a blue grid. We used the picture of the product from the recipe so that the player could tell what was cooking. When the order finished, we wanted the same picture to slide off the screen in the direction of the output cell.

<!-- decision-figure: meal-screens.gif -->

![The first exit animations on the three cooker displays](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/production/screens.gif?raw=true)

*The first comparison at quarter speed. The picture leaves the small screen towards the upper left, the middle one towards the lower right and the last one towards the right.*

The modern auto-cooker occupies three by three cells. Across its north side there are five possible destinations if we include the two corners. With a conveyor beside a storage port, the difference between two adjacent cells matters. We checked whether the animation was limited to eight directions.

The first version already used the coordinates of the selected cell. The error was at the other end of the line. We had calculated the direction from the centre of the cooker, then moved the picture in that direction from its position on the display.

<!-- decision-figure: meal-1.png -->

![Industrial cooker with a slightly off-centre display](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/meal-1.png?raw=true)
![Modern auto-cooker with the display to the left of the burners](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/meal-2.png?raw=true)
![Spacer cooker with the display above the oven door](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/meal-3.png?raw=true)

*The three textures without the display graphics. The industrial cooker takes up four cells. The modern auto-cooker and the spacer cooker each take up nine.*

On the modern auto-cooker, the burners take up the right side. The centre of the glass is 177 pixels to the left of the centre of the 1,254-pixel drawing. Even for the middle cell on the north side, the picture has to travel slightly to the right. It also sits above the percentage readout. The exact starting height depends on the shape of the icon and the camera zoom.

We measured the position and size of the glass on each drawing. We then converted the centre of the selected map cell into coordinates on that particular screen. We used the height of the glass as the unit for both axes. Scaling each axis to fit the screen independently would change the angle on the wider displays.

<!-- decision-widget: widget-1 -->

<!-- decision-figure: meal-north.mp4 -->

[![Five consecutive outputs across the north side of the modern auto-cooker](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/meal-north-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/meal-north.mp4)

*The five positions along the same edge in the game. Watch where the picture crosses the top of the display as the output moves from left to right.*

The drawing starts at the current position of the meal icon and shrinks as it moves towards that point. The screen cuts off the drawing at the edge of the glass. The part of the cooker between the glass and the output cell stays clear. The assembler places the real meal through its usual output routine.

<!-- decision-figure: meal-sequence.png -->

![Eight frames of a finished meal disappearing behind the upper left corner of the display](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/meal-sequence.png?raw=true)

*Frames from the direction test, read across each row. The percentage stays in place while the meal moves. In the last frame only a corner of the picture is still visible.*

When we tried this with a storage port, the meal arrived but the picture sometimes disappeared without moving. The first version started the slide during the short wait before the cooker tried to place a meal on the floor. We had excluded transfers from this preview because a receiver can redirect a stack or accept only part of it. A successful transfer could therefore complete without ever starting a slide.

<!-- decision-figure: meal-port.gif -->

![A packaged survival meal leaving the display towards a port at the lower left](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/meal-port.gif?raw=true)

*The storage port test at reduced speed. The completed meal moves towards the lower left of the glass. The port receives the product separately.*

We added a second opportunity to start the animation when the receiver confirms that it took the product. On the floor, the slide lasts **150 milliseconds**. For a transfer we gave it **240 milliseconds**, since the meal may already be inside storage by the time the player sees the movement. Both durations use real time. The cooker can start its next order while the previous picture is still leaving the screen.

We checked all 12 positions around the industrial cooker and all 16 around each of the larger models. Across the 44 paths measured in the game frames, the largest deviation from the intended line was 0.95 pixels. On a clear floor, all three cookers placed the meal after the same ten ticks as in the run with the animation disabled.
