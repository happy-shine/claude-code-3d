#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ClaudeCode3D.Parsers;
using ClaudeCode3D.Core;
using System.Collections.Generic;
using System.Linq;

namespace ClaudeCode3D.Editor
{
    public static class TestReplay
    {
        [MenuItem("ClaudeCode3D/Test Replay Parse")]
        public static void Test()
        {
            string path = System.IO.Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                ".claude/projects/-Users-shine-PycharmProjects/4899d1c1-8d5f-4786-836f-43281706e6e4.jsonl"
            );

            if (!System.IO.File.Exists(path))
            {
                Debug.LogError($"Session file not found: {path}");
                return;
            }

            var parser = new SessionParser();
            var events = parser.ParseSessionFile(path);

            Debug.Log($"[TestReplay] Parsed {events.Count} events from session");

            // Count by type
            var counts = new Dictionary<VizEventType, int>();
            foreach (var evt in events)
            {
                if (!counts.ContainsKey(evt.type)) counts[evt.type] = 0;
                counts[evt.type]++;
            }

            foreach (var kv in counts.OrderByDescending(x => x.Value))
                Debug.Log($"[TestReplay]   {kv.Key}: {kv.Value}");

            // Show first 10 events
            Debug.Log("[TestReplay] First 10 events:");
            for (int i = 0; i < System.Math.Min(10, events.Count); i++)
            {
                var e = events[i];
                string detail = e.data?.toolName ?? e.data?.description ?? e.data?.errorType ?? "";
                Debug.Log($"[TestReplay]   [{e.type}] {e.timestamp} {detail}");
            }
        }
    }
}
#endif
