using UnityEngine;
using ClaudeCode3D.Parsers;
using ClaudeCode3D.UI;

namespace ClaudeCode3D.Core
{
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        public enum AppMode { Menu, Replay, Live }
        public AppMode CurrentMode { get; private set; } = AppMode.Menu;

        EventBridge eventBridge;

        // Menu state
        SessionInfo[] sessions;
        Vector2 sessionScroll;
        string livePrompt = "Hello, what can you see in this directory?";
        string liveWorkDir = "";
        string liveModel = "sonnet";

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            eventBridge = GetComponent<EventBridge>();
            if (eventBridge == null)
                eventBridge = gameObject.AddComponent<EventBridge>();

            liveWorkDir = System.IO.Directory.GetCurrentDirectory();

            // Load session list
            var parser = new SessionParser();
            var list = parser.ListSessions();
            sessions = list.ToArray();

            Debug.Log($"[GameController] Found {sessions.Length} sessions");

            // Auto-start replay with first session for testing
            if (sessions.Length > 0)
            {
                Debug.Log($"[GameController] Auto-starting replay: {sessions[0].filePath}");
                // Delay one frame to let all managers initialize
                StartCoroutine(AutoStartReplay(sessions[0].filePath));
            }
        }

        System.Collections.IEnumerator AutoStartReplay(string path)
        {
            // Wait for all managers to initialize
            yield return new WaitForSeconds(1f);

            Debug.Log($"[GameController] AutoStartReplay firing, TimelineController.Instance={TimelineController.Instance != null}");

            if (TimelineController.Instance == null)
            {
                Debug.LogError("[GameController] TimelineController.Instance is null, cannot start replay");
                yield break;
            }

            StartReplay(path);
        }

        void OnGUI()
        {
            if (CurrentMode == AppMode.Menu)
                DrawMenu();
        }

        void DrawMenu()
        {
            float w = 500;
            float h = 600;
            float x = (Screen.width - w) / 2f;
            float y = (Screen.height - h) / 2f;

            GUI.Box(new Rect(x, y, w, h), "");

            GUILayout.BeginArea(new Rect(x + 20, y + 20, w - 40, h - 40));

            GUILayout.Label("Claude Code 3D", new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter });
            GUILayout.Space(20);

            // Replay section
            GUILayout.Label("-- Replay Session --");
            sessionScroll = GUILayout.BeginScrollView(sessionScroll, GUILayout.Height(200));
            if (sessions != null)
            {
                foreach (var session in sessions)
                {
                    string label = $"{session.projectName} | {session.lastModified:MM/dd HH:mm} | {session.sizeBytes / 1024}KB";
                    if (GUILayout.Button(label))
                    {
                        StartReplay(session.filePath);
                    }
                }
            }
            GUILayout.EndScrollView();

            GUILayout.Space(20);

            // Live section
            GUILayout.Label("-- Live Session --");
            GUILayout.Label("Prompt:");
            livePrompt = GUILayout.TextField(livePrompt);
            GUILayout.Label("Working Directory:");
            liveWorkDir = GUILayout.TextField(liveWorkDir);
            GUILayout.Label("Model:");
            liveModel = GUILayout.TextField(liveModel);

            if (GUILayout.Button("Start Live Session"))
                StartLive();

            GUILayout.EndArea();
        }

        void StartReplay(string sessionPath)
        {
            CurrentMode = AppMode.Replay;
            var timeline = TimelineController.Instance;
            if (timeline != null)
            {
                timeline.LoadSession(sessionPath);
                timeline.Play();
            }
            Debug.Log($"[GameController] Replay started: {sessionPath}");
        }

        void StartLive()
        {
            CurrentMode = AppMode.Live;
            eventBridge.StartLiveSession(livePrompt, liveWorkDir, liveModel);
            Debug.Log("[GameController] Live session started");
        }

        public void ReturnToMenu()
        {
            CurrentMode = AppMode.Menu;
            eventBridge.StopLiveSession();
        }
    }
}
