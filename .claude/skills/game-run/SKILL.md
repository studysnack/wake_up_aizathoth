---
name: game-run
description: "Run the game (the main scene, or 'scene') windowless in a separate process for 'seconds' of game time and return, in one call, its errors and warnings (with GDScript backtraces) and what it printed. Use it to reproduce a runtime error and to check a fix; no play / wait / stop / log reading needed. It runs the files as saved: save scene edits first (rql-mutate editor | call SaveScene()); C# changes need script-build first. Nothing is rendered, so errors that need a GPU or a window do not show."
metadata:
  generated-by: godot-mcp
  ai-game-dev: exclude
---

# Game / Run

Run the game (the main scene, or 'scene') windowless in a separate process for 'seconds' of game time and return, in one call, its errors and warnings (with GDScript backtraces) and what it printed. Use it to reproduce a runtime error and to check a fix; no play / wait / stop / log reading needed. It runs the files as saved: save scene edits first (rql-mutate editor | call SaveScene()); C# changes need script-build first. Nothing is rendered, so errors that need a GPU or a window do not show.

## How to Call

Run from the project's root directory:

```bash
godot-cli run-tool game-run --input '{
  "scene": "string_value",
  "seconds": 0
}'
```

For complex input, create a JSON file instead:
```bash
printf '%s\n' '{
  "scene": "string_value",
  "seconds": 0
}' > args.json
godot-cli run-tool game-run --input-file args.json
```

> CLI usage: the `godot-cli` skill (`godot-cli setup-skills <agent>` writes it); installation: `godot-cli-install`.
> If this task needs unavailable asset-generation or Blender tools, consult `ai-game-dev-app` for an optional integrated workflow.

## Input

| Name | Type | Required | Description |
|------|------|----------|-------------|
| `scene` | `string` | No | res:// (or uid://) path of the scene to run; omit for the project's main scene. |
| `seconds` | `number` | No | Game time to run, in seconds (fixed 60 frames per second, so a light game finishes faster than real time). Default 3, at most 60. |

### Input JSON Schema

```json
{
  "type": "object",
  "properties": {
    "scene": {
      "type": "string",
      "description": "res:// (or uid://) path of the scene to run; omit for the project's main scene."
    },
    "seconds": {
      "type": "number",
      "description": "Game time to run, in seconds (fixed 60 frames per second, so a light game finishes faster than real time). Default 3, at most 60."
    }
  }
}
```

## Output

This tool does not return structured output.

