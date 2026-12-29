# Testing

## Choose a check

| Question | Suite |
|---|---|
| Does an isolated algorithm work? | [Unit tests](../maintainers/Testing/Unit.md) |
| Does an optimized algorithm give the same result with bounded work? | Performance tests |
| Which code do the offline tests reach? | [`--coverage`](../maintainers/Testing/Unit.md#code-coverage) |
| Are modules, Defs and the package valid? | Unit tests and the Package target |
| Are translations and textures complete? | `--catalogs` |
| Do articles match the devices? | `--docs` |
| Does a machine work in the game? | [Integration](../maintainers/Testing/Integration.md) |
| Are items preserved in transfers and after loading? | `--logistics` and `--recovery` |
| Does the interface fit and respond? | [Interface](../maintainers/Testing/Interface.md) |
| Does it load with DLC or another mod? | [Compatibility](../maintainers/Testing/Compatibility.md) |
| Does a Revived colony behave the same? | [Migration](../maintainers/Testing/Migration.md) |
| Does an animation look right? | [Video](../maintainers/Testing/Video.md) |

Performance tests are deterministic. They count work and compare results. They do not measure frame time.

## Add a test

- Put it under `Tests` in the owning module and add it to the matching project in `Tests/Projects`.
- Unit projects link selected source files and do not load the game. Extract the decision from a `Building` into a small type if it needs an offline test.
- Test the behavior that failed, including its boundary. A test that repeats constants from the source gives little protection.
- For item transfer, compare the total quantity before and after the operation. Include cancellation and a partial stack.

## Report results

Report the command and result. Keep offline checks, a browser preview and a real game run separate. An unavailable game is a check that did not run, not a pass. Do not change an expected value, disable a test or raise a limit only to make the suite pass.

Game tests use fresh profiles under `artifacts/machine-tests`. Never point them at a player's saves, configuration or Workshop subscription.
