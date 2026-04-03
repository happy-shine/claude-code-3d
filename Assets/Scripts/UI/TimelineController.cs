using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Parsers;

namespace ClaudeCode3D.UI
{
    public class TimelineController : MonoBehaviour
    {
        public static TimelineController Instance { get; private set; }

        public bool IsPlaying { get; private set; }
        public float EventInterval { get; set; } = 0.5f; // seconds between events
        public float Progress => events.Count > 0 ? (float)currentEventIndex / events.Count : 0;

        List<VisualizationEvent> events = new();
        int currentEventIndex;
        float timeSinceLastEvent;

        EventBridge eventBridge;
        bool isReplayMode;

        // Interval options (seconds per event)
        readonly float[] intervalOptions = { 0.1f, 0.25f, 0.5f, 1f, 2f };
        int selectedInterval = 2; // default 0.5s

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            eventBridge = FindAnyObjectByType<EventBridge>();
        }

        public void LoadSession(string sessionFilePath)
        {
            var parser = new SessionParser();
            events = parser.ParseSessionFile(sessionFilePath);

            currentEventIndex = 0;
            timeSinceLastEvent = 0;
            isReplayMode = true;
            IsPlaying = false;

            Debug.Log($"[Timeline] Loaded {events.Count} events, interval: {EventInterval}s/event, est. duration: {events.Count * EventInterval:F0}s");
        }

        public void Play() { IsPlaying = true; }
        public void Pause() { IsPlaying = false; }

        public void Stop()
        {
            IsPlaying = false;
            currentEventIndex = 0;
            timeSinceLastEvent = 0;
        }

        public void SeekTo(float normalizedPosition)
        {
            currentEventIndex = Mathf.Clamp(
                Mathf.FloorToInt(normalizedPosition * events.Count),
                0, events.Count - 1);
            timeSinceLastEvent = 0;
        }

        void Update()
        {
            if (!isReplayMode || !IsPlaying || events.Count == 0) return;

            timeSinceLastEvent += Time.deltaTime;

            // Dispatch next event when interval elapsed
            while (timeSinceLastEvent >= EventInterval && currentEventIndex < events.Count)
            {
                eventBridge?.InjectEvent(events[currentEventIndex]);
                currentEventIndex++;
                timeSinceLastEvent -= EventInterval;
            }

            if (currentEventIndex >= events.Count)
            {
                IsPlaying = false;
                Debug.Log("[Timeline] Replay complete");
            }
        }

        void OnGUI()
        {
            if (!isReplayMode) return;

            float barHeight = 40f;
            float barY = Screen.height - barHeight - 10f;
            float barX = 120f;
            float barWidth = Screen.width - 300f;

            // Background
            GUI.Box(new Rect(barX - 10, barY - 5, barWidth + 20, barHeight + 10), "");

            // Progress bar
            GUI.Box(new Rect(barX, barY + 5, barWidth, 10), "");
            float fillWidth = barWidth * Progress;
            if (fillWidth > 0)
            {
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, new Color(0.2f, 0.7f, 0.3f));
                tex.Apply();
                GUI.DrawTexture(new Rect(barX, barY + 5, fillWidth, 10), tex);
            }

            // Scrubber (click to seek)
            if (Input.GetMouseButton(0))
            {
                Vector2 mouse = Event.current.mousePosition;
                if (mouse.y > barY && mouse.y < barY + barHeight && mouse.x > barX && mouse.x < barX + barWidth)
                {
                    float normalized = (mouse.x - barX) / barWidth;
                    SeekTo(normalized);
                }
            }

            // Play/Pause button
            if (GUI.Button(new Rect(10, barY, 50, 30), IsPlaying ? "||" : ">"))
            {
                if (IsPlaying) Pause(); else Play();
            }

            // Stop
            if (GUI.Button(new Rect(65, barY, 40, 30), "[]"))
                Stop();

            // Interval buttons (speed control)
            float speedX = barX + barWidth + 15;
            GUI.Label(new Rect(speedX, barY - 18, 200, 18), "sec/event:");
            for (int i = 0; i < intervalOptions.Length; i++)
            {
                string label = $"{intervalOptions[i]}s";
                bool isSelected = Mathf.Approximately(EventInterval, intervalOptions[i]);
                var style = isSelected ? GUI.skin.box : GUI.skin.button;
                if (GUI.Button(new Rect(speedX + i * 42, barY, 40, 30), label))
                {
                    EventInterval = intervalOptions[i];
                    selectedInterval = i;
                }
            }

            // Status display
            string statusStr = $"Event {currentEventIndex}/{events.Count} | {EventInterval}s/event";
            GUI.Label(new Rect(barX, barY - 20, 400, 20), statusStr);
        }
    }
}
