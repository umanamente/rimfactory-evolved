<!-- draft {"profile": "claude-api", "model": "claude-opus-5-6", "date": "2026-12-29", "cost": 0.36, "commit": "a670d0702b"} -->
*A draft of claude-opus-5-6, 2026-12-29, $0.36. It knows the commits up to a670d0702b.*

## Less slowdown during power shortages

When a large factory runs short of power, the game slows down less. The difference is biggest when thousands of belts wait for power.

*The notes with a line on the left are for developers.*

### Fixed

- **Machines without power** are checked less often. They still turn on again as before.

  > A transpiler on `PowerNet.PowerNetTick` ends the search at the seventh waiting consumer, except in every 30th tick. Only then does the game use the full list. It runs with `Priority.Last`. If the expected code is missing, it logs a warning and leaves the method unchanged. 74fee95

### Only for developers

- The test runner has a new option, `--coverage`. It reports the lines and branches that the unit and performance tests reach. Scenarios in the game are not counted. 8429f78

### For translators

- "runs short of power": The power grid does not supply enough electricity for all machines. Some of them stay off.
- "wait for power": The belts are switched on but get no electricity yet. They do not wait for items or a colonist.
- "are checked less often": The game itself checks whether these machines can turn on again. No colonist inspects or repairs them.
- "They still turn on again as before": "They" are the machines without power. When there is enough power, they start by the same rules as in the previous version.
