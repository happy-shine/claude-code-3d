using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using Newtonsoft.Json.Linq;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Data
{
    public class FileStackManager : MonoBehaviour
    {
        public static FileStackManager Instance { get; private set; }

        // Per-agent we now keep three stacks keyed by "agentId:category"
        readonly Dictionary<string, FileStack> stacks = new();
        readonly Dictionary<string, string> toolUseIdToName = new();
        readonly Dictionary<string, string> toolUseIdToInput = new();
        EventBridge eventBridge;

        // Category colors
        static readonly Color ReadColor  = new(0.3f, 0.6f, 0.9f);
        static readonly Color EditColor  = new(0.9f, 0.7f, 0.2f);
        static readonly Color OtherColor = new(0.7f, 0.7f, 0.7f);

        // Desk-relative X offsets for each stack (left / center / right)
        const float ReadX  = -1.2f;
        const float EditX  =  0.0f;
        const float OtherX =  1.2f;
        const float StackY =  0.5f; // height above desk origin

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

                    // File operation completed - add file to the correct stack
                    if (evt.data?.toolResult != null)
                    {
                        string content = BuildContent(toolName, toolInput, evt.data.toolResult);
                        string filePath = evt.data.filePath;
                        // Try to extract filePath from toolInput if not present in event data
                        if (string.IsNullOrEmpty(filePath) && !string.IsNullOrEmpty(toolInput))
                        {
                            filePath = TryExtractFilePath(toolInput);
                        }
                        FileCategory cat = CategorizeTool(toolName);

                        // Try to extract an image from content or toolInput
                        TryExtractImage(content, toolInput, out Texture2D imageTexture);

                        AddFile(agentId, toolName, filePath, content, cat, imageTexture);
                    }
                    break;

                case VizEventType.LLMTurn:
                    // Update context size visualization on all stacks for this agent
                    UpdateContextSize(agentId, evt.data?.inputTokens ?? 0);
                    break;

                case VizEventType.ContextCompact:
                    // Shrink all stacks for this agent
                    ShrinkStacks(agentId);
                    break;
            }
        }

        static FileCategory CategorizeTool(string toolName)
        {
            return toolName switch
            {
                "Read" => FileCategory.Read,
                "Edit" => FileCategory.Edit,
                _      => FileCategory.Other
            };
        }

        static Color ColorForCategory(FileCategory cat)
        {
            return cat switch
            {
                FileCategory.Read => ReadColor,
                FileCategory.Edit => EditColor,
                _                 => OtherColor
            };
        }

        static float XOffsetForCategory(FileCategory cat)
        {
            return cat switch
            {
                FileCategory.Read => ReadX,
                FileCategory.Edit => EditX,
                _                 => OtherX
            };
        }

        void AddFile(string agentId, string toolName, string filePath, string content, FileCategory cat, Texture2D imageTexture = null)
        {
            Debug.Log($"[FileStackManager] AddFile: agent={agentId} tool={toolName} cat={cat} path={filePath} hasImage={imageTexture != null}");
            var stack = GetOrCreateStack(agentId, cat);
            if (stack != null)
            {
                stack.AddFile(toolName, filePath, content, cat, imageTexture);
                Debug.Log($"[FileStackManager] File added to {cat} stack for {agentId}");
            }
            else
            {
                Debug.LogWarning($"[FileStackManager] Could not get/create {cat} stack for agent={agentId} (desk not found)");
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

        static readonly Regex ImagePathRegex = new(
            @"(?:^|[""'\s,;:=])([^\s""']+\.(?:png|jpg|jpeg|gif|bmp))\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        static readonly Regex Base64DataRegex = new(
            @"""data""\s*:\s*""([A-Za-z0-9+/=\s]+)""",
            RegexOptions.Compiled);

        void TryExtractImage(string content, string toolInput, out Texture2D texture)
        {
            texture = null;

            // 1. Check toolInput for an explicit image_path field
            if (!string.IsNullOrEmpty(toolInput))
            {
                try
                {
                    var obj = JObject.Parse(toolInput);
                    string imagePath = obj["image_path"]?.ToString();
                    if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                    {
                        texture = LoadTextureFromFile(imagePath);
                        if (texture != null) return;
                    }
                }
                catch { /* not JSON or no image_path */ }
            }

            string combined = (content ?? "") + "\n" + (toolInput ?? "");

            // 2. Base64 image detection: content contains "type":"base64" and "data":"..."
            if (combined.Contains("\"type\":\"base64\"") || combined.Contains("\"type\": \"base64\""))
            {
                var match = Base64DataRegex.Match(combined);
                if (match.Success)
                {
                    try
                    {
                        string base64 = match.Groups[1].Value.Replace("\n", "").Replace("\r", "").Replace(" ", "");
                        byte[] bytes = System.Convert.FromBase64String(base64);
                        var tex = new Texture2D(2, 2);
                        if (tex.LoadImage(bytes))
                        {
                            texture = tex;
                            return;
                        }
                        Object.Destroy(tex);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"[FileStackManager] Failed to decode base64 image: {e.Message}");
                    }
                }
            }

            // 3. Image file path detection
            var pathMatch = ImagePathRegex.Match(combined);
            if (pathMatch.Success)
            {
                string path = pathMatch.Groups[1].Value;
                if (File.Exists(path))
                {
                    texture = LoadTextureFromFile(path);
                    if (texture != null) return;
                }
            }
        }

        static Texture2D LoadTextureFromFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(bytes))
                    return tex;
                Object.Destroy(tex);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[FileStackManager] Failed to load image from {path}: {e.Message}");
            }
            return null;
        }

        void UpdateContextSize(string agentId, int tokens)
        {
            foreach (FileCategory cat in System.Enum.GetValues(typeof(FileCategory)))
            {
                string key = $"{agentId}:{cat}";
                if (stacks.TryGetValue(key, out var stack))
                    stack.UpdateContextIndicator(tokens);
            }
        }

        void ShrinkStacks(string agentId)
        {
            foreach (FileCategory cat in System.Enum.GetValues(typeof(FileCategory)))
            {
                string key = $"{agentId}:{cat}";
                if (stacks.TryGetValue(key, out var stack))
                    stack.Compact();
            }
        }

        FileStack GetOrCreateStack(string agentId, FileCategory cat)
        {
            string key = $"{agentId}:{cat}";
            if (!stacks.TryGetValue(key, out var stack))
            {
                var desk = Scene.DeskManager.Instance?.GetDesk(agentId);
                if (desk == null) return null;

                float xOffset = XOffsetForCategory(cat);
                Color color = ColorForCategory(cat);

                // Create stack root
                var stackObj = new GameObject($"FileStack_{agentId}_{cat}");
                stackObj.transform.position = desk.deskTransform.position + new Vector3(xOffset, StackY, 0);
                stackObj.transform.SetParent(desk.deskTransform);

                stack = stackObj.AddComponent<FileStack>();
                stack.category = cat;

                // Create a thin colored indicator bar above the stack
                var indicator = GameObject.CreatePrimitive(PrimitiveType.Cube);
                indicator.name = $"Indicator_{cat}";
                indicator.transform.SetParent(stackObj.transform);
                indicator.transform.localPosition = new Vector3(0, -0.05f, 0); // just below where files start
                indicator.transform.localScale = new Vector3(0.5f, 0.015f, 0.35f); // thin bar
                var indicatorMat = MaterialFactory.Create(color);
                indicator.GetComponent<Renderer>().material = indicatorMat;

                // Disable collider on indicator so it doesn't interfere with file clicks
                var col = indicator.GetComponent<Collider>();
                if (col != null) col.enabled = false;

                stacks[key] = stack;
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
        public FileCategory category;
        readonly List<GameObject> files = new();
        int maxContextTokens = 200000; // 200k context window
        float currentContextRatio = 0;

        public void AddFile(string toolName, string filePath, string content, FileCategory cat, Texture2D imageTexture = null)
        {
            if (transform == null) return;

            var file = GameObject.CreatePrimitive(PrimitiveType.Cube);
            file.name = $"File_{files.Count}";
            file.transform.SetParent(transform);
            file.transform.localPosition = new Vector3(0, files.Count * 0.08f, 0);
            file.transform.localScale = new Vector3(0.5f, 0.06f, 0.35f);

            // Color by category
            Color color = cat switch
            {
                FileCategory.Read => new Color(0.3f, 0.6f, 0.9f),
                FileCategory.Edit => new Color(0.9f, 0.7f, 0.2f),
                _                 => new Color(0.7f, 0.7f, 0.7f)
            };

            var mat = MaterialFactory.Create(color);
            file.GetComponent<Renderer>().material = mat;

            // Attach file info for click-to-preview
            var info = file.AddComponent<FileInfoComponent>();
            info.toolName = toolName;
            info.filePath = filePath;
            info.content = content;
            info.category = cat;

            // Attach image data if present
            if (imageTexture != null)
            {
                info.imageTexture = imageTexture;
                info.hasImage = true;

                // Show a tiny thumbnail on the cube's top face by setting material texture
                mat.mainTexture = imageTexture;
            }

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

                Color color = category switch
                {
                    FileCategory.Read => new Color(0.3f, 0.6f, 0.9f),
                    FileCategory.Edit => new Color(0.9f, 0.7f, 0.2f),
                    _                 => new Color(0.7f, 0.7f, 0.7f)
                };
                var mat = MaterialFactory.Create(color);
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
