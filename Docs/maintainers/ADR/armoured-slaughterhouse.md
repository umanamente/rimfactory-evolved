# Containing explosions in the armoured slaughterhouse

<!-- summary: Why the armoured slaughterhouse exists: it contains the explosions of animals such as boomalopes, and warns about effects of other mods that it does not know. -->

The first automatic slaughterhouse used a gripper to pull an animal into a wooden enclosure. Two red doors closed over the opening. During the first tests the animal disappeared into the machine, but the blood appeared on the ground where it had been standing.

Moving the effect to the machine raised a second question. A boomalope explodes when it dies. With the original equipment, that explosion could start a fire in the middle of the workshop. We wanted the player to be able to process these animals automatically, and we wanted a reason to build a more expensive machine for them.

We kept the risk on the original machine, called the **Advanced slaughterhouse** in the construction menu. We then drew three proposals for a second model, the **Armored slaughterhouse T2**. All three proposals occupied 3 × 3 cells. We kept the wooden frame and the position of the gripper so we could compare the covers directly.

<!-- decision-figure: chamber-bolt.png -->

![Two red doors secured by four bolts, with the flash visible through two windows](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/chamber-bolt.png?raw=true)
![A circular hatch with a locking ring around the window](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/chamber-ring.png?raw=true)
![Three horizontal armour plates with narrow viewing slots](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/chamber-plates.png?raw=true)

*The original designs during the explosion. The first used four sliding bolts, the second a rotating lock and the third three separate plates.*

We chose the first version because it was closest to the original slaughterhouse. The red doors were still recognisable, and the bolts and windows showed what had been added. Once the doors closed, the windows also gave us a place to show the difference between processing an ordinary animal and containing an explosion.

<!-- decision-figure: SlaughterIcon.png -->

![Standard slaughterhouse before damage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/SlaughterIcon.png?raw=true)
![The scorched cover of the damaged standard model](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/SlaughterScorched.png?raw=true)
![Armoured slaughterhouse with the two viewing windows](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/BoltIcon.png?raw=true)

*The standard model, its damaged appearance and the armoured model. The scorch marks identify a machine that needs repair.*

On the standard model we moved the centre of the explosion to the machine. In the test below the boomalope started three cells away. The blast damaged the machine and started four fires. We also applied internal damage equal to a quarter of the machine’s maximum hit points and broke the mechanism. The internal damage applies once per cycle, even if several effects occur.

<!-- decision-figure: chamber-standard.mp4 -->

[![A boomalope drawn into the standard machine, followed by a blast and fires around the housing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/chamber-standard-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/chamber-standard.mp4)

*Standard model in the test colony. The machine went from 200 hit points to 137. It refused another animal until it was repaired. The repair also cleared the scorch marks.*

For the armoured version we separated the flash drawn behind the windows from the explosion that would normally affect the map. We checked the result by recording the machine’s hit points, the number of explosions on the map and the number of fires.

<!-- decision-figure: chamber-armoured.mp4 -->

[![An armoured slaughterhouse containing a boomalope with a flash visible through the windows](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/chamber-armoured-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/chamber-armoured.mp4)

*Armoured model in the same test. The flash is visible inside the chamber. The machine kept all 450 hit points.*

| Animal | Machine | Hit points | Fires |
|---|---|---:|---:|
| Boomalope | Standard | 200 → 137 | 4 |
| Boomalope | Armoured | 450 → 450 | 0 |
| Boomrat | Armoured | 450 → 450 | 0 |
| Sheep | Armoured | 450 → 450 | 0 |

Each test produced one carcass. The numbers for the standard machine describe this particular explosion. The additional damage from the blast and the number of fires can vary.

Animals added by other mods made it necessary to look at the effect attached to an animal. In one compatibility test we deliberately gave a sheep an explosive effect and a silver drop. That is why a sheep appeared to explode in one of the development recordings. The ordinary sheep in the table had neither modification.

<!-- decision-figure: animal-filter.png -->

![Animal selection and processing settings on the standard model](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/livestock/animal-filter.png?raw=true)

*The standard machine lists Explosion for the boomalope and Toxic cloud for the toxalope. The player can check the effect before enabling either species.*

We recognise several common effects, including explosions, gas releases, extra drops and the removal of the carcass. We inspect the definitions without running the effect, since running it could create an item or roll a random drop while the player is looking at the settings. If a mod supplies behaviour we cannot identify, the panel warns the player before they enable the species. The player can still proceed, but the armoured model may be unable to contain that effect.

One test used a rule that could drop an item and cause an explosion in the same event. We checked the information supplied to the panel. At a chance of zero the rule contributed no warning. At 30% it reported a possible explosion. At 100% it reported a certain one. We then kept the rule’s name and removed the fields we expected to find. The result changed to “unknown”. Treating a missing number as zero would have hidden a risk from the player.
