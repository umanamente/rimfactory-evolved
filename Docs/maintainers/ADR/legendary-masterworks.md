# How often should the art machine make a Legendary sculpture?

<!-- summary: The chance that Thornsworth's art machine prints one of the five Legendary memorial sculptures, and how it was tested. -->

The first working version of the [five memorials](thornsworth-prints.md) kept the quality of the original sculpture. In that test the printer made all five designs as Masterworks. We wanted each of the five to be Legendary. Before changing the rule we checked what that would give a colony with several printers.

We started with the quality that came out of the machine. Thornsworth’s art machine worked at skill level 14. In the test setup it had neither a creative inspiration nor a production specialist’s bonus. We finished 1,500 orders for large wooden sculptures. We got 409 Excellent sculptures, 33 Masterworks and no Legendary ones.

<!-- decision-figure: edition-machine.png -->

![The housing of Thornsworth’s art machine with an empty chamber](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/edition-machine.png?raw=true)
![The machine selected with the new collection tab still empty](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-empty.png?raw=true)

*The machine and its collection before the first discovery. Ordinary orders for large sculptures are enough to start the collection.*

We found two percentages in the old code that were easy to misread. A Masterwork had a 15 per cent chance of getting special artwork. A Legendary piece had a 33 per cent chance. The machine had already determined the quality by then. Raising the second percentage would have made no difference to any of those 1,500 orders.

We also compared intact large sculptures made from the same amount of steel. We used market value so we could compare the objects without the effects of a particular trade.

| Quality | Beauty | Market value in silver |
| --- | ---: | ---: |
| Excellent | 300 | 445 |
| Masterwork | 500 | 745 |
| Legendary | 800 | 1,490 |

Promoting one steel Masterwork doubled its market value and added 300 beauty. If a printer could keep doing that indefinitely, a workshop set to repeat the recipe forever would keep receiving the bonus long after the player had seen every drawing.

We decided to keep the normal quality roll. Only a large sculpture that had already reached Masterwork on Thornsworth’s machine would get a second chance. We compared five possible rates for that second roll.

<!-- decision-figure: edition-chamber.mp4 -->

[![The open and frosted chambers in the original study of a large jade sculpture](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/edition-chamber-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/edition-chamber.mp4)

*The large sculpture from the printer animation study. The two views show the same stage of the order through clear and frosted openings. The shape here is an ordinary jade sculpture.*

We used the skill 14 quality calculation to estimate how often the machine would make a Masterwork. It came to about 2.14 per cent of large orders. That gave us a way to compare the proposals without having to run each workshop for several years.

<!-- decision-widget: widget-1 -->

At **25 per cent of Masterworks**, about 0.536 per cent of all large orders would produce a memorial while there were designs left. That works out to one discovery per 187 orders on average. A quarter of all orders would have meant one every four.

We chose 25 per cent and limited the promotion to [one copy of each design per save](one-of-each.md). An unsuccessful roll leaves the Masterwork alone. We make the check once, even if the game processes the product again while packing it. A sculptor working by hand can still make an ordinary Legendary sculpture under the game’s own rules.

<!-- decision-figure: edition-batch.png -->

![A complete set of five prints and three steles from the English quality test](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/edition-batch.png?raw=true)
![The same five prints and three monuments at a normal camera distance](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/edition-small.png?raw=true)

*The English test run reached the fifth design on order 665. The two views show the same test floor. The three steles in front were built separately.*

To check the percentage itself we gave the machine 40,000 qualifying Masterworks, resetting the collection before each trial. Exactly 10,000 of those trials produced a memorial. We then ran 1,200 trials at other qualities and got none.

For the last check we took the other routes through production. We completed 180 orders by hand, including 21 Masterworks or better, and 100 machine orders for small and grand sculptures. None of those orders entered the memorial draw.
