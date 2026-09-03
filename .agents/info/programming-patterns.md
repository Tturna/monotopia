# Programming Patterns — Monotopia

Follow these patterns exactly for all new and modified code. Do not apply general C# or enterprise conventions unless they match what is specified here. The codebase favors **directness, minimal ceremony, and pragmatism** over abstraction and defensive boilerplate.

When reading existing code, you may encounter older files missing `#nullable enable` or with minor indentation inconsistencies. **Follow this document for all new work.**

---

## File Layout

Every script file follows this order with no extra blank lines:

```cs
using System;
using System.Collections.Generic;
using Godot;

#nullable enable
public partial class MyClass : Node2D
{
    // ...
}
```

- `using` statements at the top. No namespace declaration (global namespace is standard for Godot).
- `#nullable enable` is **required** in every new file.
- Classes are `public partial` (required for Godot scripts). Abstract classes are `public abstract partial`.

---

## Indentation and Bracing

- **Use tabs for indentation.** Never use spaces.
- **Allman style**: Opening braces are on their own line for classes, methods, `if`, `foreach`, `while`, `switch`, etc.
- **Omit braces ONLY for single-line guard clauses** that `return`, `continue`, or `break`. The condition must be short and trivial. Everything else gets braces.

**Good**
```cs
if (!Multiplayer.IsServer()) return;

if (turnTimer <= 0) return;

foreach (var thing in allThings)
{
    DoSomething(thing);
}

if (longCondition1 &&
    longCondition2 ||
    anotherCondition1 &&
    anotherCondition2)
{
    DoSomething();
}
```

**Bad**
```cs
if (condition) DoSomething();

if (condition)
    DoSomething();

foreach (var t in ts) myFunc(t);

if (simpleCon)
{
    return;
}
```

---

## Naming Conventions

| Kind | Style | Example |
|------|-------|---------|
| Classes / structs / records | `PascalCase` | `EmpireController`, `UnitAction` |
| Methods / properties / events | `PascalCase` | `TryMoveToTile`, `HasSelection` |
| Private instance fields | `camelCase`, **explicit `private`** | `private EmpireController playerEmpire;` |
| Public static fields / singletons | `PascalCase` | `public static TileGrid Instance` |
| Constants | `PascalCase` | `BaseProductGenerationRate`, `BuildingUpgradeCost` |
| Local variables / parameters | `camelCase` | `var totalRate = 0;` |
| Delegates | `XxxHandler` | `public delegate void SelectionChangedHandler(EmpireController empire);` |
| Event instances | Drop the `Handler` suffix | `public event SelectionChangedHandler? SelectionChanged;` |
| Record positional parameters | `PascalCase` (they become public properties) | `bool IsDisabled = false` |

**Never prefix private fields with `_`.** Never use Hungarian notation.

Use `this.` only to disambiguate a field from a parameter with the same name. Use `base.` when calling an overridden Godot callback like `base._Ready()`.

---

## Nullability

- Initialize `[Export]` fields and fields set in `_Ready` with `null!`:
  ```cs
  [Export]
  private PackedScene empireScene = null!;
  private UIController uiController = null!;
  ```
- Prefer `is not null` and `is null` over `!= null` and `== null`.
- Use `out var _` for discarded `out` parameters.
- Use `?` on nullable reference types in `out` parameters: `out TileController? tileController`.

---

## Line Length

- No hard column limit, but keep lines readable.
- Break long conditionals with operators at the **start** of continuation lines.
- Long argument lists may break with one argument per line.

```cs
if (target is StoreTileController store && store.OwnerEmpire != this ||
    target is FactoryTileController factory && factory.OwnerEmpire != this)
{
    throw new InvalidOperationException("...");
}
```

---

## Comments

- **Keep comments minimal.** Code must be self-documenting with descriptive identifiers.
- Do not add XML doc comments (`/// <summary>`) to private methods or trivial properties.
- Comments are acceptable only for:
  - `TODO` markers
  - Complex algorithm explanations (e.g., pathfinding, geometric math)
  - Multiplayer architecture notes (e.g., "only call on server")
- Do not write comments that explain what the code does.

---

## Access Modifiers

- Always specify `private` explicitly.
- Default to `private`. Make members `public`, `protected`, or `internal` only when required.
- Use `init` accessors for properties that are set during construction but never modified after.

---

## Modern C# Features

- Use `var` when the type is obvious from the right-hand side.
- Use collection expressions: `return [item1, item2];`
- Use target-typed `new()`: `var dict = new Dictionary<Vector2I, int>();`
- Use pattern matching: `is`, `is not`, `switch` expressions.
- Use `record class` for simple immutable data carriers.

---

## Error Handling

- Throw `InvalidOperationException` for invalid game state, unauthorized client actions, or "this should never happen" conditions.
- Throw `ArgumentOutOfRangeException` for bad arguments.
- **Fail fast.** Do not return `false` or use `GD.Print` for programmer errors. Exceptions are preferred.
- Avoid bloating functions with redundant assertions. Validate state concisely but meaningfully. If an invalid state would be caught downstream with a clear error, do not add redundant validation.
- Use `DebugUtility.Print()` only for transient debug diagnostics and network tracing. It will be stripped from release builds.
- Error messages can be blunt and direct: `"This should never happen"`, `"Wtf are you doing"`.

---

## Multiplayer / RPC Patterns

Use this exact pattern when a client needs to mutate state:

```cs
[Rpc(mode: MultiplayerApi.RpcMode.AnyPeer)]
public void RequestDoSomething(int arg)
{
    if (!Multiplayer.IsServer())
    {
        RpcId(1, MethodName.RequestDoSomething, arg);
        return;
    }

    // Validate
    // Mutate
    Rpc(MethodName.SyncDoSomething, arg);
}

[Rpc(CallLocal = true)]
private void SyncDoSomething(int arg)
{
    // Apply state
}
```

Rules:
- Client entry points are named `RequestX`.
- Server broadcast methods are named `SyncX` or `SetX`.
- Use `MethodName.MethodName` (Godot 4 generated constants), never string literals.
- Explicitly specify `CallLocal = true` or `CallLocal = false`.
- If a helper must only run on the server, guard it with `throw new InvalidOperationException()`.
- Don't create unnecessary middleman functions for syncing state unless they make complicated business logic more readable.

---

## Godot Patterns

- **Finding nodes**: Use `GodotUtilities.FindNodeOfType<T>(rootNode)` for managers and singletons. Use `FindChild("NodeName")` for UI sub-nodes. Do **not** use `GetNode` with hardcoded paths like `"../Player/Camera2D"`.
- **Singletons**: Set `public static Instance` in `_EnterTree()`.
- **Cleanup**: Use `QueueFree()` to remove nodes.
- **Deferred operations**: Use `CallDeferred` when modifying the node tree during callbacks.

---

## The `Try` Pattern

For nullable lookups, use the `TryGet` pattern with an `out` parameter initialized to a safe default:

```cs
public static bool TryGetTile(Vector2I tilePosition, out TileController? tileController)
{
    tileController = null;
    if (!tileMap.ContainsKey(tilePosition)) return false;
    tileController = tileMap[tilePosition];
    return true;
}
```

---

## Helper Functions and Abstraction

- Helper functions and private methods are used to break up complex logic, but the codebase avoids excessive indirection.
- Do not extract one-liners into methods unless the name adds significant clarity or the logic is reused.
- `static` utility classes (`GodotUtilities`, `Collision`, `DebugUtility`, `EntitySelector`) are used for cross-cutting concerns.
- Do not create unnecessary interfaces, abstract base classes, or service layers. Favor direct, readable code.

---

## Pragmatism and Tech Debt

- `TODO` comments are acceptable for known incomplete work.
- String-based `FindChild` lookups in UI code are accepted tech debt. Do not over-engineer strongly typed UI references unless a node is accessed in many places.
- Hardcoded inline values are acceptable for one-off UI math or scene layout.
- If a robust system would take significantly more effort, a `TODO` with a simpler working solution is preferred.

---

## Anti-Patterns — Do Not Do

1. **Spaces for indentation** — use tabs.
2. **K&R / same-line braces** — always Allman.
3. **Braces on single-line guard clauses** — `if (x) return;` is correct.
4. **`_` prefix on private fields** — never.
5. **XML docs on private members** — waste of space.
6. **`== null` / `!= null`** — use `is null` / `is not null`.
7. **Soft-failing on invalid state** — throw exceptions.
8. **`GetNode` with node paths** — use `FindNodeOfType` or `FindChild`.
9. **Making everything `public`** — default to `private`.
10. **Over-abstracting** — no unnecessary interfaces or base classes.
11. **Ignoring `#nullable enable`** — required in every new file.
12. **Not using `MethodName.` for RPCs** — use Godot's generated constants.
13. **Using `GD.Print` directly** — use `DebugUtility.Print()` for debug output.
