# Stopping a transfer arm while it still has power

A new transfer arm has a pickup cell, a delivery cell and a power connection. It also has a switch that determines whether it should take anything. We leave that switch off at first so the player can set the [route](editing-an-arm-route.md) and the item filter before the first pickup.

The old command bar had separate buttons for pulling items and taking forbidden items. The choice between one item and a stack was in a tab. The game also supplied its usual power button.

<!-- decision-figure: grab-before.png -->

![An earlier build with Toggle pulling and Pull forbidden on the command bar](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-before.png?raw=true)

*The two extraction commands beside Route in an earlier test build. The lightning bolt farther to the left schedules a change to the power switch.*

We wanted to reduce the number of controls on the bar. In the first prototype we put three arms side by side, gave them different rules and showed how much each one would take from a stack of twelve. We could see the effect of every setting, but it took a large panel to explain what was enabled on each arm.

<!-- decision-figure: ux10-arm-panel0.png -->

![The first group editor with three arms and a sample stack of twelve](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-arm-panel0.png?raw=true)
![A simpler proposal putting the power and extraction switches side by side](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-arm-simple0.png?raw=true)

*Two early studies with English labels. In the second one we separated the switch that needs a colonist from the one the player can change immediately.*

The timing mattered when we tried to stop a line. Clicking the power button creates a job. A colonist has to get to the machine and flick the switch. While the colonist is elsewhere the arm can keep taking items. Turning off extraction takes effect as soon as the player clicks it.

<!-- decision-figure: arm-straight.gif -->

![Two powered transfer arms moving stacks from left to right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/arm-straight.gif?raw=true)

*A normal transfer cycle on the Mk.I and Mk.II. Both arms have a supply of items on the left. As long as the next pickup is allowed, neither needs to wait for a colonist.*

We kept the standard power command where players already knew to find it. We put the three pickup rules in a small window above a single **Extraction** button. A player who only needs to pause the line can turn **Operation** off and leave the other two rows alone.

<!-- decision-figure: ux10-arm-styles0.png -->

![Outline symbols for operation, quantity and forbidden items](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-arm-styles0.png?raw=true)
![Small coloured objects beside the same three settings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-arm-styles1.png?raw=true)
![A third proposal with the symbols on coloured tiles](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-arm-styles2.png?raw=true)

*The three icon treatments. We chose the outline set. The symbols stay in the left column when the highlighted choices on the right change.*

We opened the window on a Mk.I arm set to take whole stacks and skip forbidden items. We stopped it, changed the quantity to one, allowed forbidden items and started it again. We checked each change while the window was still open, then closed it and read the settings back.

<!-- decision-figure: grab-01-single.png -->

![Running with whole stacks and forbidden items excluded](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-01-single.png?raw=true)
![Extraction off with the two pickup rules unchanged](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-02-stop.png?raw=true)
![Running again, taking one item at a time and allowing forbidden items](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-03-rules.png?raw=true)

*The three states of the same arm in the game. The power command stays available beside the settings commands.*

The group test used three arms. Two were running. The middle arm took one item at a time, and the other two took whole stacks. The last two arms could pick up forbidden items. A single on or off mark for the group would have given the wrong answer for at least one arm.

We showed how many arms had each rule and left mixed choices unselected. We switched the whole group off. The middle arm still had its one-item setting and the first arm still skipped forbidden items.

<!-- decision-figure: grab-04-group-mixed.png -->

![Three arms with different pickup settings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-04-group-mixed.png?raw=true)
![All three stopped with different quantities and permissions](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-05-all-stop.png?raw=true)
![All three running with identical rules after editing the other rows](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/grab-06-group-unified.png?raw=true)

*First we changed one row. We then started all three arms, selected one item at a time and told them to skip forbidden items.*

We made the window close when the selection changes. Opening Route also closes Extraction, so the player cannot leave a set of rules for three arms open over the controls for a single one.
