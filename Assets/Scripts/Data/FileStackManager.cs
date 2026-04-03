using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json.Linq;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Data
{
    public class FileStackManager : MonoBehaviour
    {
        public static FileStackManager Instance { get; private set; }

        readonly Dictionary<string, FileStack> stacks = new();
        readonly Dictionary<string, string> toolUseIdToName = new();
        readonly Dictionary<string, string> toolUseIdToInput = new();
        EventBridge eventBridge;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            eventBridge = FindAnyObjectByType<EventBridge>();
            if (eventBridge != null)
                eventBridge.OnEvent += HandleEvent;
        }

        void HandleEvent(VisualizationEvent evt)
        {
            string agentId = evt.agentId ?? "main";

            switch (evt.type)
            {
                case VizEventType.ToolStart:
                    // Track toolUseId -> toolName and toolInput so we can resolve on ToolEnd
                    if (evt.data?.toolUseId != null && evt.data.toolName != null)
                    {
                        toolUseIdToName[evt.data.toolUseId] = evt.data.toolName;
                        if (evt.data.toolInput != null)
                            toolUseIdToInput[evt.data.toolUseId] = evt.data.toolInput;
                        Debug.Log($"[FileStackManager] ToolStart: {evt.data.toolName} (id={evt.data.toolUseId}) agent={agentId}");
                    }
                    break;

                case VizEventType.ToolEnd:
                    // Resolve tool name from tracked ToolStart events
                    string toolName = evt.data?.toolName;
                    string toolInput = null;
                    if (string.IsNullOrEmpty(toolName) && evt.data?.toolUseId != null)
                    {
                        toolUseIdToName.TryGetValue(evt.data.toolUseId, out toolName);
                        toolUseIdToInput.TryGetValue(evt.data.toolUseId, out toolInput);
                        toolUseIdToName.Remove(evt.data.toolUseId);
                        toolUseIdToInput.Remove(evt.data.toolUseId);
                    }
                    toolName ??= "file";

                    Debug.Log($"[FileStackManager] ToolEnd: {toolName} agent={agentId} hasResult={evt.data?.toolResult != null}");

                    // File operation completed - add file to stack
                    if (evt.data?.toolResult != null)
                    {
                        string content = BuildContent(toolName, toolInput, evt.data.toolResult);
                        string filePath = evt.data.filePath;
                        // Try to extract filePath from toolInput if not present in event data
                        if (string.IsNullOrEmpty(filePath) && !string.IsNullOrEmpty(toolInput))
                        {
                            filePath = TryExtractFilePath(toolInput);
                        }
                        AddFile(agentId, toolName, filePath, content);
                    }
                    break;

                case VizEventType.LLMTurn:
                    // Update context size visualization
                    UpdateContextSize(agentId, evt.data?.inputTokens ?? 0);
                    break;

                case VizEventType.ContextCompact:
                    // Shrink the file stack
                    ShrinkStack(agentId);
                    break;
            }
        }

        void AddFile(string agentId, string toolName, string filePath, string content = null)
        {
            Debug.Log($"[FileStackManager] AddFile: agent={agentId} tool={toolName} path={filePath}");
            var stack = GetOrCreateStack(agentId);
            if (stack != null)
            {
                stack.AddFile(toolName, filePath, content);
                Debug.Log($"[FileStackManager] File added to stack for {agentId}");
            }
            else
            {
                Debug.LogWarning($"[FileStackManager] Could not get/create stack for agent={agentId} (desk not found)");
            }
        }

        string BuildContent(string toolName, string toolInput, string toolResult)
        {
            // For Edit tools, format as git diff
            if (toolName == "Edit" && !string.IsNullOrEmpty(toolInput))
            {
                try
                {
                    var inputObj = JObject.Parse(toolInput);
                    string oldStr = inputObj["old_string"]?.ToString();
                    string newStr = inputObj["new_string"]?.ToString();
                    if (oldStr != null && newStr != null)
                    {
                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine("--- old");
                        sb.AppendLine("+++ new");
                        foreach (var line in oldStr.Split('\n'))
                            sb.AppendLine("- " + line);
                        foreach (var line in newStr.Split('\n'))
                            sb.AppendLine("+ " + line);
                        return sb.ToString();
                    }
                }
                catch
                {
                    // Fall through to default
                }
            }

            // For all other tools, use the raw tool result (truncated if huge)
            if (toolResult != null && toolResult.Length > 4000)
                return toolResult.Substring(0, 4000) + "\n... (truncated)";
            return toolResult;
        }

        string TryExtractFilePath(string toolInput)
        {
            try
            {
                var obj = JObject.Parse(toolInput);
                return obj["file_path"]?.ToString();
            }
            catch
            {
                return null;
            }
        }

        void UpdateContextSize(string agentId, int tokens)
        {
            var stack = GetOrCreateStack(agentId);
            if (stack != null)
                stack.UpdateContextIndicator(tokens);
        }

        void ShrinkStack(string agentId)
        {
            var stack = GetOrCreateStack(agentId);
            if (stack != null)
                stack.Compact();
        }

        FileStack GetOrCreateStack(string agentId)
        {
            if (!stacks.TryGetValue(agentId, out var stack))
            {
                var desk = Scene.DeskManager.Instance?.GetDesk(agentId);
                if (desk == null) return null;

                var stackObj = new GameObject($"FileStack_{agentId}");
                stackObj.transform.position = desk.deskTransform.position + new Vector3(-1f, 0.5f, 0);
                stackObj.transform.SetParent(desk.deskTransform);
                stack = stackObj.AddComponent<FileStack>();
                stacks[agentId] = stack;
            }
            return stack;
        }

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }

    public class FileStack : MonoBehaviour
    {
        readonly List<GameObject> files = new();
        int maxContextTokens = 200000; // 200k context window
        float currentContextRatio = 0;

        public void AddFile(string toolName, string filePath, string content = null)
        {
            if (transform == null) return;

            var file = GameObject.CreatePrimitive(PrimitiveType.Cube);
            file.name = $"File_{files.Count}";
            file.transform.SetParent(transform);
            file.transform.localPosition = new Vector3(0, files.Count * 0.08f, 0);
            file.transform.localScale = new Vector3(0.5f, 0.06f, 0.35f);

            // Color by file type
            Color color = toolName switch
            {
                "Write" => new Color(0.4f, 0.8f, 0.4f),
                "Edit" => new Color(0.9f, 0.7f, 0.2f),
                "Read" => new Color(0.3f, 0.6f, 0.9f),
                _ => new Color(0.8f, 0.8f, 0.8f)
            };

            var mat = MaterialFactory.Create(color);
            file.GetComponent<Renderer>().material = mat;

            // Attach file info for click-to-preview
            var info = file.AddComponent<FileInfoComponent>();
            info.toolName = toolName;
            info.filePath = filePath;
            info.content = content;

            files.Add(file);

            // Wobble desk if stack is getting tall
            if (files.Count > 15)
            {
                var desk = transform.parent;
                if (desk != null)
                    StartCoroutine(WobbleDesk(desk));
            }
        }

        public void UpdateContextIndicator(int tokens)
        {
            currentContextRatio = Mathf.Clamp01((float)tokens / maxContextTokens);
        }

        public void Compact()
        {
            if (transform == null) return;

            // Remove most files, leave one "summary" file
            for (int i = files.Count - 1; i >= 1; i--)
            {
                Destroy(files[i]);
                files.RemoveAt(i);
            }

            if (files.Count == 0)
            {
                // Create summary file
                var summary = GameObject.CreatePrimitive(PrimitiveType.Cube);
                summary.name = "Summary";
                summary.transform.SetParent(transform);
                summary.transform.localPosition = Vector3.zero;
                summary.transform.localScale = new Vector3(0.5f, 0.06f, 0.35f);

                var mat = MaterialFactory.Create(new Color(1f, 1f, 0.5f));
                summary.GetComponent<Renderer>().material = mat;
                files.Add(summary);
            }
        }

        System.Collections.IEnumerator WobbleDesk(Transform desk)
        {
            float duration = 0.3f;
            float elapsed = 0;
            Vector3 originalRot = desk.eulerAngles;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float wobble = Mathf.Sin(elapsed * 30f) * 0.5f * (1f - elapsed / duration);
                desk.eulerAngles = originalRot + new Vector3(wobble, 0, wobble * 0.5f);
                yield return null;
            }
            desk.eulerAngles = originalRot;
        }
    }
}
