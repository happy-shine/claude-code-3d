using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Data
{
    public class FileStackManager : MonoBehaviour
    {
        public static FileStackManager Instance { get; private set; }

        readonly Dictionary<string, FileStack> stacks = new();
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
                case VizEventType.ToolEnd:
                    // File operation completed - add file to stack
                    if (evt.data?.toolResult != null)
                    {
                        AddFile(agentId, evt.data.toolName ?? "file", evt.data.filePath);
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

        void AddFile(string agentId, string toolName, string filePath)
        {
            var stack = GetOrCreateStack(agentId);
            stack.AddFile(toolName, filePath);
        }

        void UpdateContextSize(string agentId, int tokens)
        {
            var stack = GetOrCreateStack(agentId);
            stack.UpdateContextIndicator(tokens);
        }

        void ShrinkStack(string agentId)
        {
            var stack = GetOrCreateStack(agentId);
            stack.Compact();
        }

        FileStack GetOrCreateStack(string agentId)
        {
            if (!stacks.TryGetValue(agentId, out var stack))
            {
                var desk = Scene.DeskManager.Instance?.GetDesk(agentId);
                if (desk == null) return new FileStack(null);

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

        public FileStack(Transform parent) { }

        public void AddFile(string toolName, string filePath)
        {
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

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            file.GetComponent<Renderer>().material = mat;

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

                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(1f, 1f, 0.5f));
                mat.color = new Color(1f, 1f, 0.5f);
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
