# Common pitfalls

| Mistake | What happens | Do this instead |
|---|---|---|
| Renaming a `defName`, class or `Scribe` key | Old saves lose buildings or settings | Keep it, or add and test a conversion |
| Reading only the edited XML file | An inherited value or a patch overrides it | Follow parents, patches and load conditions |
| Taking a reserved stack | A colonist's job breaks or an item moves out of their hands | Check `StockReservations` at the time of transfer |
| Trusting an earlier search result | A machine takes an item that moved or vanished | Validate it again before splitting |
| Assuming that a merge consumed the whole source | The remainder is lost | Handle the remaining stack |
| Spawning an item that is saved in a machine | The save contains it twice | Keep it in one holder |
| Dropping refunds onto a belt | The belt carries ingredients away | Use `PRFMapComponent.ReturnIngredient` |
| Clearing a full output by destroying it | Resources disappear | Keep it and retry |
| Creating a new delegate to cancel a callback | The old callback still runs | Store and reuse the delegate |
| Caching across maps or loads | A machine uses objects from another game | Clear by map and on disposal |
| Using real time for a machine animation | It moves while the game is paused | Use game time |
| Updating the world texture only | The construction menu shows the old device | Check the button and the expanded menu |
| Testing only at normal zoom and one rotation | Overlays cover the machine or text | Check all rotations and zoom levels |
| Testing only uninterrupted production | Loss or duplication appears after a load | Test power loss, a full output, cancel and restart |
| Matching other mods by a guessed name | The integration never loads | Verify the package ID and test the condition |
| Calling Linux checks a Windows or game test | A platform problem stays hidden | Name the environment that was used |
| Editing files in `artifacts` | The next package replaces them | Edit the source and package again |

Paths are case-sensitive on Linux and usually not on Windows. Match the exact case in links, XML and manifests. `Docs` starts with a capital letter, and `maintainers` does not.

If an unexpected file, failed check or conflicting instruction affects the task, describe it. Do not delete it to get a clean result.
