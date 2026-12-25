# Rotating the platform under the transfer arm

<!-- summary: The look of transfer arms: a turning platform with a green fork at the pickup side and a yellow arrow at the drop-off side. -->

We wanted to be able to follow a production line without selecting each transfer arm to check where it would put the next stack. A picture of the gripper showed where it was at that moment. Halfway through a turn, the same pose could belong to an arm carrying a load in one direction or returning empty in the other.

We put two markings on the base. The green fork marks the side where the arm picks up a stack. The yellow arrow points to the cell where it puts the stack down.

<!-- decision-figure: arm-square.png -->

![The two transfer arms at rest on their original square bases](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-square.png?raw=true)

*The early Mk.I and Mk.II in the game. The Mk.I has a sliding grip. The Mk.II has a joint between the two sections of the arm. Both are set to move goods from left to right.*

The first base filled the entire square cell. Inside it we had drawn a round bearing, with the two markings across the middle. We tried removing the square housing and mounting the arm directly on a circular platform.

<!-- decision-figure: arm-A.png -->

![Design A with a compact black platform](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-A.png?raw=true)
![Design B with a continuous steel ring](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-B.png?raw=true)
![Design C with separate steel segments](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-C.png?raw=true)

*The first three proposals for the Mk.II. We kept the same gripper and route in all three and changed the diameter and the rim of the base.*

We then tried using the orange of the gripper on the platform itself. We also drew three versions with a narrow circular rail. To compare them at map scale, we put each one in the gap between two conveyor belts.

<!-- decision-figure: arm-six.png -->

![Six additional platforms in the gap between two parallel belts](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-six.png?raw=true)

*D, E and F in the top row use an orange disc, a continuous orange rim and four orange sections. G, H and I in the lower row use a rail with different markings.*

We narrowed the choice to E and F. The next comparison was about which parts should move. In one version the arm turned on a fixed base. In the other the whole platform turned with it. We also tried an intermediate rim made of two long arcs.

<!-- decision-figure: arm-E.png -->

![Continuous orange rim on the Mk.II](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-E.png?raw=true)
![Two orange arcs on the Mk.II](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-EF.png?raw=true)
![Four orange sections on the Mk.II](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-F.png?raw=true)

*The three rims at the same point in the transfer. The gaps between the orange sections give us a way to see how far the platform has turned.*

<!-- decision-widget: widget-1 -->

With the continuous rim, rotating the base made little difference to the outline. On F, the gaps moved with the gripper and made the turn visible. We chose **F with the rotating platform** for both generations. The centre markings stay aligned with the two cells on the map. If the arrow rotated with the arm, it would point to other cells during the transfer.

<!-- decision-figure: Arm1.png -->

![The first transfer arm on its final circular base](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/Arm1.png?raw=true)
![The second transfer arm on the same base](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/Arm2.png?raw=true)
![The orange platform drawn separately from the gripper and route markings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ArmPlatform.png?raw=true)

*The two construction icons and the separate platform artwork. Keeping the rim separate allows the game to turn it without moving the route markings.*

<!-- decision-figure: arm-straight.gif -->

![The two finished arms moving stacks between opposite cells](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/arm-straight.gif?raw=true)

*Straight transfer in the game, slowed down. The arm returns to the pickup side after releasing the stack.*

<!-- decision-figure: arm-corner.gif -->

![The two arms working around corners with different output directions](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/arms/corner.gif?raw=true)

*The same design on a 90° turn. The arrows point to the output cells even while the two grippers are empty and moving back.*
