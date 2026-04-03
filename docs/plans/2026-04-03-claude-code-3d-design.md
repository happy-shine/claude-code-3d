# Claude Code 3D — Design Document

## Project Definition

- **Name**: claude-code-3d
- **Type**: Unity 6 LTS macOS app
- **Style**: Low Poly IT Office
- **Purpose**: Visualize Claude Code runtime workflow as 3D workers collaborating in an office
- **License**: Open source (data layer abstracted as event protocol for portability)

## Architecture

```
┌─────────────────────────────────────────────────┐
│                Unity App (C#)                    │
│                                                  │
│  ┌──────────┐  ┌──────────┐  ┌───────────────┐ │
│  │ 3D Scene │  │ UI       │  │ Event         │ │
│  │ Manager  │  │ Overlay  │  │ Consumer      │ │
│  └────┬─────┘  └────┬─────┘  └───────┬───────┘ │
│       │              │                │          │
│       └──────────────┴────────┬───────┘          │
│                               │                  │
│                    ┌──────────┴──────────┐       │
│                    │   EventBridge       │       │
│                    │ (IPC Consumer)      │       │
│                    └──────────┬──────────┘       │
│                               │ Unix Socket /    │
│                               │ stdin-stdout     │
└───────────────────────────────┼──────────────────┘
                                │ IPC
┌───────────────────────────────┼──────────────────┐
│              Bun Child Process                    │
│                                                   │
│  ┌─────────────────────────────────────────────┐ │
│  │ Claude Code (SDK mode)                      │ │
│  │ - query loop, tool dispatch, agent manager  │ │
│  │ - outputs JSONL event stream                │ │
│  └─────────────────────────────────────────────┘ │
│                                                   │
│  Source: bundled from claude-code repo             │
└───────────────────────────────────────────────────┘
```

### Data Modes

**History Session (Replay)**
- Read `~/.claude/projects/` JSONL session files
- SessionParser converts to unified event stream
- Timeline controller for playback (0.5x / 1x / 2x / 5x)

**Current Session (Real-time)**
- Unity spawns Bun child process running Claude Code in SDK mode
- Claude Code outputs JSONL events via stdout
- EventBridge consumes stream, dispatches to scene in real-time

### Event Protocol

All visualization driven by a unified event format:

```json
{
  "type": "agent_spawn | agent_complete | agent_kill | tool_start | tool_end | message_send | message_receive | context_compact | error | llm_turn",
  "timestamp": "ISO-8601",
  "agentId": "string",
  "agentType": "string",
  "data": { ... }
}
```

Source-specific parsers (SessionParser for history, EventBridge for live) both output this format. This abstraction enables future support for non-Claude-Code agent systems.

## Data Feasibility (Verified Against Source)

| Data Point | Status | Source |
|---|---|---|
| Session history | OK | JSONL in ~/.claude/projects/, full schema in coreSchemas.ts |
| Hook events (26 types) | OK | PreToolUse, PostToolUse, SubagentStart/Stop, PreCompact, PostCompact, etc. |
| Agent type / subagent_type | OK | agent_id + agent_type fields in hook inputs |
| Context window size | OK | usage.input_tokens + cache tokens in each API response |
| LLM turn count | OK | num_turns field in SDKResultMessage |
| Tool execution timing | Partial | elapsed_time_seconds available; start/end inferred from hook event sequence |
| File operations | OK | FilesPersistedEvent + tool_input paths |
| Error types | OK | 7 API error types + tool/permission errors, all distinguishable |
| Coordinator/Worker comms | OK | SendMessage tool_use + task-notification schema |
| Scratchpad | OK | Per-session isolated directory, feature-gated |

## 3D Scene Design

### Office Layout

```
┌──────────────────────────────────────┐
│  MEETING ROOM                        │
│  ┌────────────┐  ┌────────────────┐  │
│  │ Big Screen │  │ Whiteboard     │  │
│  │ (HTML/img/ │  │ (Scratchpad)   │  │
│  │  code)     │  │                │  │
│  └────────────┘  └────────────────┘  │
├──────────────────────────────────────┤
│                                      │
│  COORDINATOR DESK (center)           │
│  [Inbox] [LLM Turn Counter]         │
│                                      │
├──────────────────────────────────────┤
│  WORKER ZONE (dynamic expansion)     │
│                                      │
│  ┌─────┐ ┌─────┐ ┌─────┐           │
│  │Desk1│ │Desk2│ │Desk3│  ...      │
│  │+mon │ │+mon │ │+mon │  (spawn   │
│  │+file│ │+file│ │+file│   w/      │
│  │stack│ │stack│ │stack│   build    │
│  └─────┘ └─────┘ └─────┘   anim)   │
│                                      │
├──────────────────────────────────────┤
│  TOOL ROOM                           │
│  [Read] [Bash] [Edit] [Write]       │
│  [Glob] [Grep] [Web]  [MCP]        │
│  [Agent]        [Shredder]          │
├──────────────────────────────────────┤
│  BREAK ROOM (idle)        ENTRANCE   │
└──────────────────────────────────────┘
```

### Dynamic Workspace

- Each Worker spawn triggers a construction animation (hammer sounds, desk appears)
- Completed/killed Worker: desk turns gray, gathers dust, files remain clickable
- Single-Agent mode: one worker at coordinator desk
- Agent Team mode: Coordinator at command desk, Workers at individual desks

## Worker System

### Appearance (auto-assigned by agent_type)

| Agent Type | Appearance |
|---|---|
| Coordinator | Suit + tie |
| general-purpose / code | Hoodie + headphones |
| Explore / research | Glasses + notebook |
| test-runner | Magnifying glass |
| Plan | Blueprint roll |
| code-reviewer | Red pen + clipboard |
| Other | Default hoodie, random color |

### State Machine

```
                    ┌─────────┐
          spawn --> │  Idle   │ (break room, drinking coffee)
                    └────┬────┘
                         │ receive task
                    ┌────▼────┐
             ┌----> │ Working │ (at desk, typing animation)
             |      └────┬────┘
             |           │ tool call
             |      ┌────▼────────┐
             |      │ Using Tool  │ (walk to tool station, operate)
             |      └────┬────────┘
             |           │ tool returns
             └-----------┘
                         │ task done
                    ┌────▼────────┐
                    │ Reporting   │ (walk to coordinator, hand over file)
                    └────┬────────┘
                         │
              ┌──────────┼──────────┐
              ▼          ▼          ▼
         [Completed] [Error]    [Killed]
          celebrate   turn red   fade out
                      steam
```

### Desk Information Display

- **Monitor**: current tool execution content
- **File stack**: height = context window usage ratio; desk wobbles when near full
- **Mechanical counter**: LLM call turns, clicks on each turn
- **Context compaction**: worker carries file stack to shredder, feeds it in, receives one summary sheet

### Communication Visualization

- **Coordinator spawns Worker**: walks to empty zone, construction animation, hands task file to new worker
- **Worker reports back**: walks to coordinator with result file (task-notification)
- **SendMessage**: coordinator walks to worker desk, hands follow-up note
- **Scratchpad**: shared whiteboard in meeting room, workers walk up to write/read

## Interaction Design

### MVP Interactions (v1)

**Observe**
- Hover worker -> head bubble: name, agent type, status
- Left-click worker -> side panel: prompt, tool history, context size, turn count
- Left-click desk file -> content preview popup
- Left-click monitor -> enlarge current execution content

**Navigate**
- Right-drag: rotate camera
- Scroll wheel: zoom
- WASD: pan
- Double-click desk: camera fly-to closeup
- Tab: cycle focus between agents

**Timeline (replay mode)**
- Bottom timeline bar with drag-to-seek
- Speed control: 0.5x / 1x / 2x / 5x
- Event node markers (spawn / notification / error)
- Bookmark support

### Full Interactions (v2)

**Control**
- Right-click worker -> context menu: send message / pause / kill / copy ID
- Double-click coordinator -> command input panel
- External file drag-drop onto worker -> SendMessage with file content
- External file drag-drop onto desk -> file appears on desk
- External file drag-drop onto big screen -> fullscreen preview
- F key: follow selected worker camera

## Meeting Room Big Screen

| Content Type | Rendering Method |
|---|---|
| HTML | WebView plugin or screenshot-to-texture |
| Images | Texture2D.LoadImage onto screen quad |
| Code | Simple syntax highlight shader |
| Terminal output | Black background + green monospace text |

## Audio Design

| Event | Sound |
|---|---|
| Worker typing | Keyboard clicks (loop) |
| Worker walking | Footsteps |
| Tool execution | Tool-specific (shredder whir, terminal beep) |
| New desk construction | Hammer/drill |
| Error (red hot) | Short alarm buzz |
| Completion | Celebration chime |
| No background music | — |

## Tech Stack

| Component | Technology |
|---|---|
| Engine | Unity 6 LTS (6000.0.72f1) |
| Rendering | URP + Low Poly assets |
| UI | Unity UI Toolkit |
| IPC | Unix Domain Socket or Process.StandardOutput |
| JSON | Newtonsoft.Json (Unity) |
| Child Process | System.Diagnostics.Process (Bun runtime) |
| Animation | DOTween + simple skeletal |
| Modeling | ProBuilder or free Low Poly assets |
| File drag-drop | Native macOS plugin (NSPasteboard via P/Invoke) |
| HTML rendering | Unity WebView plugin or render-to-texture |

## Core Modules

| Module | Responsibility |
|---|---|
| EventProtocol | Unified event format definition |
| SessionParser | History JSONL -> event stream |
| EventBridge | Live IPC -> event stream |
| ProcessManager | Bun child process lifecycle |
| SceneManager | Office generation, dynamic desk management |
| AgentManager | Worker lifecycle (spawn/work/report/die) |
| ToolVisualizer | Tool station animation mapping |
| FileStackManager | Desk file stacks, context size visualization |
| InteractionManager | Mouse interaction (hover/click/select) |
| UIOverlay | Side panels, detail popups |
| TimelineController | Replay timeline |
| CameraController | Free/follow/closeup modes |
| AudioManager | Environment SFX |
| ScreenRenderer | Meeting room big screen content |
| FileDropHandler | External file drag-in (v2) |

## MVP Scope

### v1 (MVP)
- History replay + real-time visualization
- Low Poly office scene
- Workers auto-styled by agent type
- Dynamic desk expansion with construction animation
- Retired desks turn gray with dust
- Context size file stacks + LLM turn counter
- Shredder compaction animation
- Error = worker turns red hot
- Tool station animations
- Click-to-view-details interaction
- Timeline replay with speed control
- Environment SFX

### v2
- Right-click control (send message, kill, pause)
- External file drag-drop
- Meeting room big screen HTML rendering
- WebGL export
- Configurable office layout
- Multiple session comparison view
