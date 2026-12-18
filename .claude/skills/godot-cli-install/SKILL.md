---
name: godot-cli-install
description: "Install godot-cli and the Godot-MCP addon: Node.js requirements, npm installation, npx and troubleshooting. How to use the CLI: the godot-cli skill."
metadata:
  generated-by: godot-mcp
  ai-game-dev: include
---
# Godot CLI

Install and use `godot-cli` to call the engine's MCP tools from a terminal.

## Prerequisites

Node.js 22.14 or later and npm are required.
Check existing installations first:

```bash
node --version
npm --version
```

If needed, install a supported Node.js LTS release from https://nodejs.org/ and reopen the terminal.
On macOS with Homebrew, `brew install node@22` may require adding its executable directory to PATH.

## Install and verify

```bash
npm install -g godot-cli
godot-cli --version
godot-cli --help
```

Alternatively, use npm's temporary runner without a global installation:

```bash
npx godot-cli --help
```

Replace the leading `godot-cli` with `npx godot-cli` in subsequent examples when using this option.

## Use it

Run commands in the game project's folder; the first editor command starts a headless editor itself.
The `godot-cli` skill has the workflow (RQL recipes, exit codes). To write it into an agent's skills folder:

```bash
godot-cli setup-skills claude-code
```

`godot-cli setup-skills --list` shows the other agents. A project without an `addons/godot_mcp` folder needs `godot-cli install-plugin` once.

## Troubleshooting

- `node` or `npm` not found: finish installing Node.js, check PATH, and reopen the terminal.
- `godot-cli` not found: reopen the terminal, check the npm global executable directory in PATH, or use `npx godot-cli`.
- Global npm installation denied: use a user-owned Node.js installation or the npx alternative.
- Exit 7 (editor unreachable): check that the project has the `addons/godot_mcp` folder, then read the message for the cause.

For optional asset-generation and Blender workflows, consult the `ai-game-dev-app` skill.
