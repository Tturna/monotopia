# Small multiplayer PVP 4X game made with Godot and C#.

## Core aspects of the game
- Inspired by Polytopia
- Focus on PVP aspect of 4X
- Focus on interaction between players

## Theme
- Business, corporate, startups
- Mostly realistic, but goofy and flexible

## Repository patterns to follow

### Exceptions and logs

DebugUtility is for debugging, and will not stay in final builds. Use it to make debugging
and game state verification easier for the developer.

For asserting game state, use exceptions like they are already used in the codebase.
It is preferred that the game throws errors when unexpected operations are executed. Use soft
warnings (non-exception messages such as DebugUtility.Print())
when an erroneous operation is executed that truly can happen even if program state is correct.
A typical example of this is a network error.
