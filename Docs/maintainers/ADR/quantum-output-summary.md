# Reporting exceptional items from quantum assemblers

<!-- summary: Prime quantum assemblers send one collected report about Masterwork and Legendary items instead of a letter for each of them. -->

RimWorld normally sends a letter when someone makes a Masterwork or Legendary item. Once a prime quantum assembler had learned a recipe, it could turn out items of these qualities several times in quick succession. With several assemblers working, the player could receive a long series of letters for the same product.

We considered switching off these letters for the prime model. We still wanted to know how many Legendary items the workshop had produced, including items that had already been sold. Counting the products left in storage would have given us a different figure.

We replaced the individual letters with one entry in the alert list on the right of the screen. All prime quantum assemblers on the same map contribute to it. It appears without a sound. When there are Legendary items, the entry shows their count. Otherwise it shows the number of Masterworks. Moving the pointer over the entry shows both counts.

<!-- decision-figure: quantum-study-alert.png -->

![The first interface study with a single alert for four quantum assemblers](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/quantum-study-alert.png?raw=true)
![The prototype table with separate counts for rifles, flak vests and helmets](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/quantum-study-table.png?raw=true)

*The original interface prototype used sample data. The alert reads Legendary ×12. Opening it shows how those twelve items and four Masterworks are distributed across three recipes.*

<!-- decision-figure: quantum-notice.png -->

![A Masterwork alert on the right of the screen with the two quality counts in the tooltip](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/quantum-notice.png?raw=true)

*The first report test. The two assemblers have produced one Masterwork between them. The alert sits below the other colony notifications.*

Clicking the entry opens a table with one row per product. We kept two sets of figures. **Since last viewed** shows what has accumulated since the player closed the previous report. **All time** keeps the production totals for the map. Players can turn off the alert in this window and still open the report from an assembler.

<!-- decision-figure: quantum-report.png -->

![The All time report showing one Masterwork longsword](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/quantum-report.png?raw=true)

*The report for the same test. The longsword contributes to the Masterwork column. The checkbox controls whether the alert appears on the right.*

We record the quality once, when the assembler finishes the product. A machine may have to try several times to put a finished item down. Counting those attempts could make one longsword appear in the report more than once. We also check the item inside a packed building so that the report uses the name and quality of the actual product.

In the first version, closing the report hid the entry until the next midnight in the game. We wanted to give the player time to finish reading the other alerts. During play it looked as though the notification had stopped working. The workshop kept producing Legendary items and the checkbox was still on.

We reproduced this by closing the report at noon. The machines made seven more Legendary items and five Masterworks. At 23:59 the entry was still missing. At midnight it returned with all twelve items. The counters had been correct throughout. The waiting time depended on the time of day at which the player happened to read the report.

We changed the delay to **five real seconds** after closing a report that contains new items. We keep counting during those five seconds. A new item does not restart the timer. If it did, a machine finishing an item every four seconds could keep the entry hidden indefinitely.

We checked the two cases separately. In the first test we added a controlled batch of 38 Legendary items and 12 Masterworks during the delay. With the game paused, the entry became eligible at 5,000 milliseconds and appeared on screen at 5,047 milliseconds. In the second test we left the counters empty. After 5.25 seconds the entry was still hidden. The next qualifying item made it available immediately.

The five-second interval only controls when the alert can return. Closing the report clears the recent figures, and the lifetime totals stay in the save. Items made by colonists still use the usual quality letters.
