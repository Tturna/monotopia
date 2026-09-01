# General programming patterns to follow

Follow these programming patterns by default. Deviate from these only if a solution
requires special treatment. Report deviation to the user.

Code should always be readable and self-documenting. Avoid comments that become stale if the
business logic changes slightly. Use descriptive identifiers.

## Formatting

Never omit braces of statement blocks such as if-statements unless the condition is very short and trivial.

Good
```cs
if (con1 && con2)
{
    // body
}

if (longCon1 &&
    longCon2 ||
    anotherCon1 &&
    anotherCon2)
{
    // body
}

if (simpleCon) return;

foreach (var thing in allThings)
{
    // any body whatsoever
}
```

Bad
```cs
if (con1 && con2) callFunction();

if (longCon1 && longCon2 || anotherCon1 && anotherCon2) return;

if (simpleCon) throw new InvalidOperationException();

if (simpleCon)
{
    return;
}

foreach (var t in ts) myFunc(t);
```

## Server-side multiplayer authority and validation

When a client needs to mutate state, have it request the action and have the server validate
it. Don't trust a client to provide valid state.

```cs
[Rpc(mode: MultiplayerApi.RpcMode.AnyPeer)]
public void RequestDoSomething(int someArg)
{
    if (!Multiplayer.IsServer())
    {
        RpcId(1, MethodName.RequestDoSomething, someArg);
        return;
    }

    // Validate action
    // Perform action
    Rpc(MethodName.SyncActionOrNewState, someArg);
}

[Rpc()]
private void SyncActionOrNewState(int someArg)
{
    // Do action as a replay or just pass in new state and set it here if it's trivial
}
```

If the requested action is complex and should be split into multiple functions before syncing,
assert that those functions are not called by clients using `throw new InvalidOperationException()`.

Don't create unnecessary middleman functions for syncin state unless they make complicated
business logic more readable.

## Exceptions and logs

DebugUtility is for debugging, and will not stay in final builds. Use it to make debugging
and game state verification easier for the developer.

For asserting game state, use exceptions like they are already used in the codebase.
It is preferred that the game throws errors when unexpected operations are executed,
instead of merely printing a warning. Use soft warnings (non-exception messages such as
DebugUtility.Print()) when an erroneous operation is executed that truly can happen
even if program state is correct. A typical example of this is a network error.

Avoid bloating functions with assertions. Game state should be validated concisely but
meaningfully. If state is unexpected, but the symptom would be caught downstream anyway so
that a human could reasonably figure out the issue, do not perform redundant validation.
