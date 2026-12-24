# Coding rules

## Style

- Write code, comments and commit messages in English. Leave the older comments in other languages unless you are changing that code.
- Follow the file you are editing. Newer files use file-scoped namespaces, collection expressions and primary constructors. Older files use block namespaces.
- C# and solution files use CRLF. Markdown and Python use LF. `.gitattributes` applies this.
- Prefer `internal` for new types. Other mods may depend on existing public members, so do not remove or rename them casually.
- Comment on a constraint or a reason that the code cannot show. Do not narrate each statement.

## State and lifetime

- Decide who owns each piece of state. A building owns its settings and progress. A map component owns state shared by one map. Static fields must not hold maps, things or game state.
- Subscribe in `SpawnSetup` or `PostSpawnSetup` and unsubscribe in `DeSpawn` or `PostDeSpawn`. Handle a map that is disposed without despawning its buildings.
- A building can move with a gravship, be minified, or be replaced by a blueprint. Check these paths when you add references or caches.
- Register delayed callbacks through `MapTickManager`. Cancel them when the machine resets. Reuse the same delegate instance, because cancellation compares it.

## Hot paths

These run every tick, every frame or for each item.

- Avoid LINQ chains, closures and new collections in code that runs for thousands of objects. The rest of the code may use LINQ.
- Spread periodic work with a per-object phase, such as `IsHashIntervalTick` or `TickPhase`.
- Put a long search in the deferred queue with a limit per tick. Validate the result again before using it, because the world may have changed.
- A cache needs a named owner and an invalidation rule for each input. Clear it on map changes and load.
- Do not modify a list while enumerating it. Item placement can call back into the same storage.

## Errors

- An exception in one machine must not stop the others. `MapTickManager` already isolates its callbacks.
- Do not catch an exception to hide an invalid state. Log enough context to find the machine and avoid repeating the message every tick.
- Never recover by deleting an item. Place it nearby or keep it in the map's retry queue.
