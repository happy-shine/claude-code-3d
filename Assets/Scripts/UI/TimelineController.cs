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
        public float PlaybackSpeed { get; set; } = 1f;
        public float Progress => totalDuration > 0 ? currentTime / totalDuration : 0;

        List<VisualizationEvent> events = new();
        int currentEventIndex;
        float currentTime;
        float totalDuration;
        float startTimestamp;

        EventBridge eventBridge;
        bool isReplayMode;

        // UI
        readonly float[] speedOptions = { 0.5f, 1f, 2f, 5f };
        int selectedSpeed = 1;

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

            if (events.Count > 0)
            {
                startTimestamp = (float)events[0].ParsedTime.Subtract(events[0].ParsedTime.Date).TotalSeconds;
                var lastTime = events[events.Count - 1].ParsedTime;
                totalDuration = (float)(lastTime - events[0].ParsedTime).TotalSeconds;
            }

            currentEventIndex = 0;
            currentTime = 0;
            isReplayMode = true;
            IsPlaying = false;

            Debug.Log($"[Timeline] Loaded {events.Count} events, duration: {totalDuration:F1}s");
        }

        public void Play() { IsPlaying = true; }
        public void Pause() { IsPlaying = false; }
        public void Stop() { IsPlaying = false; currentTime = 0; currentEventIndex = 0; }

        public void SeekTo(float normalizedTime)
        {
            currentTime = normalizedTime * totalDuration;
            // Find correct event index
            currentEventIndex = 0;
            float targetTime = currentTime;
            for (int i = 0; i < events.Count; i++)
            {
                float eventTime = (float)(events[i].ParsedTime - events[0].ParsedTime).TotalSeconds;
                if (eventTime > targetTime) break;
                currentEventIndex = i;
            }
        }

        void Update()
        {
            if (!isReplayMode || !IsPlaying || events.Count == 0) return;

            currentTime += Time.deltaTime * PlaybackSpeed;

            // Dispatch events that should have fired by now
            while (currentEventIndex < events.Count)
            {
                float eventTime = (float)(events[currentEventIndex].ParsedTime - events[0].ParsedTime).TotalSeconds;
                if (eventTime > currentTime) break;

                eventBridge?.InjectEvent(events[currentEventIndex]);
                currentEventIndex++;
            }

            // Check if replay complete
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
            float barWidth = Screen.width - 240f;

            // Background
            GUI.Box(new Rect(barX - 10, barY - 5, barWidth + 20, barHeight + 10), "");

            // Progress bar
            GUI.Box(new Rect(barX, barY + 5, barWidth, 10), "");
            GUI.Box(new Rect(barX, barY + 5, barWidth * Progress, 10), "");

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

            // Speed buttons
            float speedX = barX + barWidth + 15;
            for (int i = 0; i < speedOptions.Length; i++)
            {
                string label = $"{speedOptions[i]}x";
                if (GUI.Button(new Rect(speedX + i * 40, barY, 38, 30), label))
                {
                    PlaybackSpeed = speedOptions[i];
                    selectedSpeed = i;
                }
            }

            // Time display
            string timeStr = $"{currentTime:F1}s / {totalDuration:F1}s ({events.Count} events)";
            GUI.Label(new Rect(barX, barY - 20, 300, 20), timeStr);
        }
    }
}
