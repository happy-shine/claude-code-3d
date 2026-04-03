# Claude Code 3D Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Build a Unity 6 Low Poly 3D visualization of Claude Code's runtime workflow — showing agents as office workers collaborating in an IT office.

**Architecture:** Unity C# app spawns Bun child process running Claude Code in SDK stream-json mode. JSONL events flow via stdout into Unity's EventBridge, which drives 3D scene updates. History sessions are parsed from ~/.claude/projects/ JSONL files. A unified EventProtocol abstraction makes the visualization engine source-agnostic.

**Tech Stack:** Unity 6 LTS (URP), C#, Bun/Node child process, Unix socket/stdout IPC, DOTween, ProBuilder, Newtonsoft.Json

---

## Phase 1: Foundation (Event System + Basic Scene)

### Task 1: Unity Project Setup & Dependencies

**Files:**
- Modify: `Packages/manifest.json`
- Create: `Assets/Plugins/Newtonsoft.Json.dll` (via NuGet or Unity Package)

**Step 1: Add required packages to manifest.json**

Add to dependencies:
```json
{
  "com.unity.probuilder": "6.0.4",
  "com.unity.textmeshpro": "3.2.0-pre.12",
  "com.unity.ugui": "2.0.0"
}
```

**Step 2: Install Newtonsoft.Json**

```bash
# Download and place in Assets/Plugins, or add via Unity Package Manager:
# com.unity.nuget.newtonsoft-json
```

Add to manifest.json:
```json
"com.unity.nuget.newtonsoft-json": "3.2.1"
```

**Step 3: Create folder structure**

```
Assets/
  Scripts/
    Core/           # EventProtocol, EventBridge, ProcessManager
    Parsers/        # SessionParser, EventMapper
    Scene/          # SceneManager, DeskManager
    Agents/         # AgentManager, AgentController, AgentAppearance
    Tools/          # ToolVisualizer, ToolStation
    Interaction/    # InteractionManager, CameraController
    UI/             # UIOverlay, DetailPanel, TimelineController
    Audio/          # AudioManager
    Data/           # FileStackManager, ScreenRenderer
  Scenes/
  Prefabs/
    Office/         # Desk, Chair, Monitor, etc.
    Agents/         # Worker models by type
    Tools/          # Tool station prefabs
    Effects/        # Particles, indicators
  Materials/
  Audio/
    SFX/
  Editor/
```

**Step 4: Commit**

```bash
git init
git add -A
git commit -m "feat: initial Unity project with dependencies and folder structure"
```

---

### Task 2: Event Protocol Definition

**Files:**
- Create: `Assets/Scripts/Core/EventProtocol.cs`

**Step 1: Define the unified event types**

```csharp
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ClaudeCode3D.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum EventType
    {
        AgentSpawn,
        AgentComplete,
        AgentKill,
        ToolStart,
        ToolEnd,
        MessageSend,
        MessageReceive,
        ContextCompact,
        Error,
        LLMTurn,
        FileChanged,
        SessionStart,
        SessionEnd
    }

    [Serializable]
    public class VisualizationEvent
    {
        public EventType type;
        public string timestamp;
        public string agentId;
        public string agentType;
        public string parentAgentId;
        public EventData data;

        public DateTime ParsedTime => DateTime.Parse(timestamp);
    }

    [Serializable]
    public class EventData
    {
        // Agent events
        public string prompt;
        public string description;
        public string result;
        public string status; // completed, failed, killed

        // Tool events
        public string toolName;
        public string toolInput;
        public string toolResult;
        public string toolUseId;
        public float elapsedSeconds;

        // LLM turn
        public int turnNumber;
        public int inputTokens;
        public int outputTokens;
        public int contextSize;

        // Error
        public string errorType;
        public string errorMessage;

        // Context compact
        public string compactTrigger; // manual, auto
        public int preTokens;

        // File
        public string filePath;
        public string fileOperation; // read, write, edit

        // Message
        public string messageContent;
    }
}
```

**Step 2: Commit**

```bash
git add Assets/Scripts/Core/EventProtocol.cs
git commit -m "feat: define unified event protocol"
```

---

### Task 3: Session Parser (History Replay)

**Files:**
- Create: `Assets/Scripts/Parsers/SessionParser.cs`
- Create: `Assets/Scripts/Parsers/ClaudeCodeMapper.cs`

**Step 1: Build the JSONL session file parser**

SessionParser reads ~/.claude/projects/ JSONL files and converts them to VisualizationEvent list.

```csharp
// SessionParser.cs
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Parsers
{
    public class SessionParser
    {
        public List<VisualizationEvent> ParseSessionFile(string filePath)
        {
            var events = new List<VisualizationEvent>();
            foreach (string line in File.ReadLines(filePath))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var json = JObject.Parse(line);
                    var mapped = ClaudeCodeMapper.MapToEvent(json);
                    if (mapped != null)
                        events.Add(mapped);
                }
                catch { /* skip malformed lines */ }
            }
            events.Sort((a, b) => a.ParsedTime.CompareTo(b.ParsedTime));
            return events;
        }

        public List<string> ListSessions()
        {
            var sessions = new List<string>();
            string basePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".claude", "projects"
            );
            if (!Directory.Exists(basePath)) return sessions;

            foreach (var projectDir in Directory.GetDirectories(basePath))
            foreach (var sessionDir in Directory.GetDirectories(projectDir))
            {
                var jsonlFiles = Directory.GetFiles(sessionDir, "*.jsonl");
                sessions.AddRange(jsonlFiles);
            }
            return sessions;
        }
    }
}
```

**Step 2: Build the Claude Code JSONL -> EventProtocol mapper**

```csharp
// ClaudeCodeMapper.cs
using Newtonsoft.Json.Linq;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Parsers
{
    public static class ClaudeCodeMapper
    {
        public static VisualizationEvent MapToEvent(JObject json)
        {
            string type = json["type"]?.ToString();
            string timestamp = json["timestamp"]?.ToString()
                ?? System.DateTime.UtcNow.ToString("o");

            switch (type)
            {
                case "assistant":
                    return MapAssistantMessage(json, timestamp);
                case "user":
                    return MapUserMessage(json, timestamp);
                case "result":
                    return MapResultMessage(json, timestamp);
                case "system":
                    return MapSystemMessage(json, timestamp);
                case "progress":
                    return MapProgressMessage(json, timestamp);
                default:
                    return null;
            }
        }

        static VisualizationEvent MapAssistantMessage(JObject json, string ts)
        {
            var message = json["message"];
            if (message == null) return null;

            // Check for tool_use in content blocks
            var content = message["content"] as JArray;
            if (content != null)
            {
                foreach (var block in content)
                {
                    if (block["type"]?.ToString() == "tool_use")
                    {
                        string toolName = block["name"]?.ToString();

                        // Agent spawn
                        if (toolName == "Agent" || toolName == "dispatch_agent")
                        {
                            var input = block["input"];
                            return new VisualizationEvent
                            {
                                type = EventType.AgentSpawn,
                                timestamp = ts,
                                agentId = block["id"]?.ToString(),
                                agentType = input?["subagent_type"]?.ToString() ?? "general-purpose",
                                data = new EventData
                                {
                                    prompt = input?["prompt"]?.ToString(),
                                    description = input?["description"]?.ToString()
                                }
                            };
                        }

                        // SendMessage
                        if (toolName == "SendMessage")
                        {
                            return new VisualizationEvent
                            {
                                type = EventType.MessageSend,
                                timestamp = ts,
                                agentId = block["input"]?["to"]?.ToString(),
                                data = new EventData
                                {
                                    messageContent = block["input"]?["message"]?.ToString()
                                }
                            };
                        }

                        // Regular tool use
                        return new VisualizationEvent
                        {
                            type = EventType.ToolStart,
                            timestamp = ts,
                            data = new EventData
                            {
                                toolName = toolName,
                                toolUseId = block["id"]?.ToString(),
                                toolInput = block["input"]?.ToString()
                            }
                        };
                    }
                }
            }

            // LLM turn (assistant response with usage)
            var usage = message["usage"];
            if (usage != null)
            {
                return new VisualizationEvent
                {
                    type = EventType.LLMTurn,
                    timestamp = ts,
                    data = new EventData
                    {
                        inputTokens = usage["input_tokens"]?.Value<int>() ?? 0,
                        outputTokens = usage["output_tokens"]?.Value<int>() ?? 0
                    }
                };
            }

            return null;
        }

        static VisualizationEvent MapUserMessage(JObject json, string ts)
        {
            // Check for tool_result (tool end)
            var message = json["message"];
            var content = message?["content"] as JArray;
            if (content != null)
            {
                foreach (var block in content)
                {
                    if (block["type"]?.ToString() == "tool_result")
                    {
                        return new VisualizationEvent
                        {
                            type = EventType.ToolEnd,
                            timestamp = ts,
                            data = new EventData
                            {
                                toolUseId = block["tool_use_id"]?.ToString(),
                                toolResult = block["content"]?.ToString()
                            }
                        };
                    }
                }
            }
            return null;
        }

        static VisualizationEvent MapResultMessage(JObject json, string ts)
        {
            string subtype = json["subtype"]?.ToString();
            if (subtype != null && subtype.StartsWith("error"))
            {
                return new VisualizationEvent
                {
                    type = EventType.Error,
                    timestamp = ts,
                    data = new EventData
                    {
                        errorType = subtype,
                        errorMessage = json["error"]?.ToString()
                    }
                };
            }

            return new VisualizationEvent
            {
                type = EventType.SessionEnd,
                timestamp = ts,
                data = new EventData
                {
                    turnNumber = json["num_turns"]?.Value<int>() ?? 0
                }
            };
        }

        static VisualizationEvent MapSystemMessage(JObject json, string ts)
        {
            string subtype = json["subtype"]?.ToString();

            if (subtype == "compact_boundary")
            {
                var meta = json["compact_metadata"];
                return new VisualizationEvent
                {
                    type = EventType.ContextCompact,
                    timestamp = ts,
                    data = new EventData
                    {
                        compactTrigger = meta?["trigger"]?.ToString(),
                        preTokens = meta?["pre_tokens"]?.Value<int>() ?? 0
                    }
                };
            }

            return null;
        }

        static VisualizationEvent MapProgressMessage(JObject json, string ts)
        {
            var progressData = json["data"];
            string progressType = progressData?["type"]?.ToString();

            if (progressType == "tool_progress")
            {
                return new VisualizationEvent
                {
                    type = EventType.ToolStart, // update existing
                    timestamp = ts,
                    data = new EventData
                    {
                        toolName = progressData?["tool_name"]?.ToString(),
                        toolUseId = progressData?["tool_use_id"]?.ToString(),
                        elapsedSeconds = progressData?["elapsed_time_seconds"]?.Value<float>() ?? 0
                    }
                };
            }

            return null;
        }
    }
}
```

**Step 3: Commit**

```bash
git add Assets/Scripts/Parsers/
git commit -m "feat: session parser and Claude Code JSONL mapper"
```

---

### Task 4: Event Bridge (Real-time IPC)

**Files:**
- Create: `Assets/Scripts/Core/EventBridge.cs`
- Create: `Assets/Scripts/Core/ProcessManager.cs`

**Step 1: Build the Bun child process manager**

```csharp
// ProcessManager.cs
using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace ClaudeCode3D.Core
{
    public class ProcessManager : IDisposable
    {
        Process process;
        public event Action<string> OnLineReceived;
        public event Action<int> OnProcessExited;
        public bool IsRunning => process != null && !process.HasExited;

        public void StartClaudeCode(string prompt, string workingDir = null,
            string model = null, string permissionMode = "default")
        {
            string claudePath = FindClaudeBinary();
            if (claudePath == null)
            {
                UnityEngine.Debug.LogError("[ProcessManager] claude binary not found");
                return;
            }

            string args = $"\"{prompt}\" --print --output-format=stream-json --include-partial-messages --include-hook-events";
            if (model != null) args += $" --model {model}";
            args += $" --permission-mode {permissionMode}";

            var startInfo = new ProcessStartInfo
            {
                FileName = claudePath,
                Arguments = args,
                WorkingDirectory = workingDir ?? Directory.GetCurrentDirectory(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };

            process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null) OnLineReceived?.Invoke(e.Data);
            };
            process.Exited += (s, e) => OnProcessExited?.Invoke(process.ExitCode);

            process.Start();
            process.BeginOutputReadLine();
            UnityEngine.Debug.Log("[ProcessManager] Claude Code started");
        }

        public void SendInput(string message)
        {
            if (IsRunning)
                process.StandardInput.WriteLine(message);
        }

        public void Kill()
        {
            if (IsRunning)
            {
                process.Kill();
                UnityEngine.Debug.Log("[ProcessManager] Claude Code killed");
            }
        }

        public void Dispose()
        {
            Kill();
            process?.Dispose();
        }

        static string FindClaudeBinary()
        {
            // Check common locations
            string[] paths = {
                "/usr/local/bin/claude",
                "/opt/homebrew/bin/claude",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".claude", "local", "claude"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".npm", "bin", "claude")
            };

            foreach (var p in paths)
                if (File.Exists(p)) return p;

            // Try PATH
            try
            {
                var which = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "which",
                        Arguments = "claude",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                which.Start();
                string result = which.StandardOutput.ReadToEnd().Trim();
                which.WaitForExit();
                if (File.Exists(result)) return result;
            }
            catch { }

            return null;
        }
    }
}
```

**Step 2: Build the EventBridge that consumes JSONL and dispatches events**

```csharp
// EventBridge.cs
using System;
using System.Collections.Concurrent;
using Newtonsoft.Json.Linq;
using UnityEngine;
using ClaudeCode3D.Parsers;

namespace ClaudeCode3D.Core
{
    public class EventBridge : MonoBehaviour
    {
        public event Action<VisualizationEvent> OnEvent;

        readonly ConcurrentQueue<VisualizationEvent> pendingEvents = new();
        ProcessManager processManager;

        public bool IsLive => processManager != null && processManager.IsRunning;

        public void StartLiveSession(string prompt, string workingDir = null, string model = null)
        {
            processManager = new ProcessManager();
            processManager.OnLineReceived += HandleLine;
            processManager.OnProcessExited += code =>
                Debug.Log($"[EventBridge] Claude Code exited with code {code}");
            processManager.StartClaudeCode(prompt, workingDir, model);
        }

        public void StopLiveSession()
        {
            processManager?.Kill();
            processManager?.Dispose();
            processManager = null;
        }

        public void InjectEvent(VisualizationEvent evt)
        {
            pendingEvents.Enqueue(evt);
        }

        void HandleLine(string jsonLine)
        {
            try
            {
                var json = JObject.Parse(jsonLine);
                var evt = ClaudeCodeMapper.MapToEvent(json);
                if (evt != null)
                    pendingEvents.Enqueue(evt);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EventBridge] Parse error: {e.Message}");
            }
        }

        void Update()
        {
            while (pendingEvents.TryDequeue(out var evt))
                OnEvent?.Invoke(evt);
        }

        void OnDestroy()
        {
            StopLiveSession();
        }
    }
}
```

**Step 3: Commit**

```bash
git add Assets/Scripts/Core/
git commit -m "feat: process manager and event bridge for live IPC"
```

---

## Phase 2: 3D Office Scene

### Task 5: Office Scene Builder

**Files:**
- Create: `Assets/Scripts/Scene/OfficeSceneManager.cs`
- Create: `Assets/Scripts/Scene/DeskManager.cs`

**Step 1: Build the office scene generator**

OfficeSceneManager creates the Low Poly office layout at runtime using URP materials. DeskManager handles dynamic desk spawning with construction animation.

Key responsibilities:
- Generate floor, walls, meeting room, tool room, break room
- CreateMat() helper uses URP Lit shader (learned from MMORPG project)
- DeskManager.SpawnDesk() with construction animation (scale up from zero + particle dust)
- DeskManager.RetireDesk() turns desk gray, adds dust particles

Reference the AutoSceneSetup pattern from the MMORPG project for URP material creation.

**Step 2: Commit**

---

### Task 6: Agent Controller (Worker System)

**Files:**
- Create: `Assets/Scripts/Agents/AgentManager.cs`
- Create: `Assets/Scripts/Agents/AgentController.cs`
- Create: `Assets/Scripts/Agents/AgentAppearance.cs`
- Create: `Assets/Scripts/Agents/AgentStateMachine.cs`

**Step 1: AgentManager**

Singleton that tracks all active agents. Listens to EventBridge for AgentSpawn/AgentComplete/AgentKill. Creates/destroys AgentController instances. Maps agentId -> AgentController.

**Step 2: AgentController**

MonoBehaviour on each worker GameObject. Contains:
- AgentStateMachine (Idle, Working, UsingTool, Reporting, Error, Completed, Killed)
- Movement (walk to tool station, walk to coordinator, walk to desk)
- DOTween for smooth movement and rotation

**Step 3: AgentAppearance**

Assigns visual appearance based on agentType:
- Coordinator: suit material + tie mesh
- general-purpose: hoodie + headphones
- Explore: glasses
- test-runner: magnifying glass accessory
- Plan: blueprint roll
- Default: random color hoodie

**Step 4: AgentStateMachine**

State transitions driven by VisualizationEvents:
- ToolStart -> walk to tool station, play operate animation
- ToolEnd -> walk back to desk
- Error -> turn red, emit steam particles
- ContextCompact -> carry files to shredder
- AgentComplete -> celebration animation
- AgentKill -> fade out

**Step 5: Commit**

---

### Task 7: Tool Stations

**Files:**
- Create: `Assets/Scripts/Tools/ToolStation.cs`
- Create: `Assets/Scripts/Tools/ToolVisualizer.cs`

**Step 1: ToolStation**

Each tool type has a physical station in the tool room:
- Read: filing cabinet
- Bash: terminal workstation
- Edit: desk with pen
- Write: printing station
- Glob/Grep: search desk with magnifying glass
- Web: globe/antenna station
- MCP: server rack
- Agent: spawn pod
- Shredder: shredder machine (context compaction)

**Step 2: ToolVisualizer**

Maps tool_name from events to the correct ToolStation position. Manages agent movement to/from tool stations.

**Step 3: Commit**

---

### Task 8: Desk Information Display

**Files:**
- Create: `Assets/Scripts/Data/FileStackManager.cs`
- Create: `Assets/Scripts/Data/DeskDisplay.cs`

**Step 1: FileStackManager**

Manages file stack objects on each desk:
- Stack height proportional to context window usage
- New files appear with drop animation
- Context compact shrinks the stack
- Desk wobble when stack is > 80% capacity

**Step 2: DeskDisplay**

Manages per-desk UI elements:
- Monitor texture (shows current tool execution)
- Mechanical counter (LLM turn number, DOTween digit flip)
- File stack (3D cubes representing files)

**Step 3: Commit**

---

## Phase 3: Interaction & UI

### Task 9: Camera Controller

**Files:**
- Create: `Assets/Scripts/Interaction/CameraController.cs`

Modes:
- Free: right-drag rotate, scroll zoom, WASD pan
- Follow: track selected agent
- Closeup: fly to desk on double-click
- Tab: cycle focus between agents

**Commit**

---

### Task 10: Interaction Manager

**Files:**
- Create: `Assets/Scripts/Interaction/InteractionManager.cs`
- Create: `Assets/Scripts/Interaction/Selectable.cs`

Hover detection via raycast -> show head bubble (name, type, status).
Left-click -> select agent, open detail panel.
Left-click desk file -> content preview.
Left-click monitor -> enlarge view.

**Commit**

---

### Task 11: UI Overlay

**Files:**
- Create: `Assets/Scripts/UI/UIOverlay.cs`
- Create: `Assets/Scripts/UI/DetailPanel.cs`
- Create: `Assets/Scripts/UI/HeadBubble.cs`

UI Toolkit based:
- Side detail panel: agent prompt, tool history, context size, turn count
- Head bubble: world-space canvas above agent, shows name + status
- Content preview popup: file contents with basic syntax coloring

**Commit**

---

### Task 12: Timeline Controller (Replay)

**Files:**
- Create: `Assets/Scripts/UI/TimelineController.cs`

- Bottom bar UI with scrubber
- Speed buttons: 0.5x, 1x, 2x, 5x
- Event markers on timeline (spawn=green, error=red, notification=blue)
- Bookmark support
- Feeds events to EventBridge.InjectEvent() at appropriate pace

**Commit**

---

## Phase 4: Audio & Polish

### Task 13: Audio Manager

**Files:**
- Create: `Assets/Scripts/Audio/AudioManager.cs`

SFX triggers:
- Typing: loop while Working state
- Footsteps: loop while moving
- Tool-specific: shredder whir, terminal beep
- Construction: hammer on desk spawn
- Error: short alarm buzz
- Completion: chime

No background music. All SFX use AudioSource.PlayOneShot with spatial blend for 3D.

**Commit**

---

### Task 14: Meeting Room Big Screen

**Files:**
- Create: `Assets/Scripts/Data/ScreenRenderer.cs`

- Render code as monospace text texture
- Render images as Texture2D on screen quad
- Terminal output: black background + green text
- HTML: defer to v2 (WebView plugin)

**Commit**

---

## Phase 5: Integration & Build

### Task 15: Main Game Controller

**Files:**
- Create: `Assets/Scripts/Core/GameController.cs`

Top-level orchestrator:
- Mode selection UI: "Replay Session" / "Live Session"
- Replay: show session picker -> SessionParser -> TimelineController -> EventBridge
- Live: prompt input -> ProcessManager -> EventBridge -> scene
- Wire all managers together

**Commit**

---

### Task 16: Editor Build Script & Scene Setup

**Files:**
- Create: `Assets/Scripts/Editor/BuildApp.cs`
- Create: `Assets/Scripts/Editor/SetupDefaultScene.cs`

- Create Main.unity scene with GameController + EventBridge + managers
- Build script for macOS app
- Bundle claude-code source into StreamingAssets (for self-contained distribution)

**Commit**

---

### Task 17: Build & Test

**Step 1: Compile project**

```bash
/Applications/Unity/Hub/Editor/6000.0.72f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics \
  -projectPath /Users/shine/PycharmProjects/claude-code-3d \
  -buildTarget StandaloneOSX \
  -logFile /tmp/cc3d-compile.log -quit
```

**Step 2: Fix any compilation errors**

**Step 3: Build macOS app**

```bash
/Applications/Unity/Hub/Editor/6000.0.72f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics \
  -projectPath /Users/shine/PycharmProjects/claude-code-3d \
  -executeMethod BuildApp.BuildMacOS \
  -logFile /tmp/cc3d-build.log -quit
```

**Step 4: Test replay mode with a real session file**

**Step 5: Test live mode with a simple prompt**

**Step 6: Screenshot and send to user**

**Step 7: Commit and tag**

```bash
git tag v0.1.0-mvp
git commit -m "feat: MVP build - replay + live visualization"
```

---

## Execution Order Summary

| Phase | Tasks | Estimated Steps |
|-------|-------|----------------|
| 1. Foundation | Tasks 1-4 (project, protocol, parser, bridge) | ~20 steps |
| 2. 3D Scene | Tasks 5-8 (office, agents, tools, desk display) | ~25 steps |
| 3. Interaction | Tasks 9-12 (camera, interaction, UI, timeline) | ~20 steps |
| 4. Polish | Tasks 13-14 (audio, big screen) | ~10 steps |
| 5. Integration | Tasks 15-17 (controller, build, test) | ~15 steps |

**Total: 17 tasks, ~90 steps**

## Dependencies

```
Task 1 (setup)
  └→ Task 2 (protocol)
      ├→ Task 3 (parser)
      └→ Task 4 (bridge)
          └→ Task 5 (office scene)
              ├→ Task 6 (agents) → Task 7 (tools) → Task 8 (desk display)
              ├→ Task 9 (camera) → Task 10 (interaction) → Task 11 (UI)
              └→ Task 12 (timeline)
          └→ Task 13 (audio)
          └→ Task 14 (big screen)
              └→ Task 15 (game controller) → Task 16 (build script) → Task 17 (build & test)
```
