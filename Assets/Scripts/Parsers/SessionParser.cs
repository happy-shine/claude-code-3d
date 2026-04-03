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
                    var mapped = ClaudeCodeMapper.MapToEvents(json);
                    events.AddRange(mapped);
                }
                catch { }
            }
            events.Sort((a, b) => a.ParsedTime.CompareTo(b.ParsedTime));
            return events;
        }

        public List<SessionInfo> ListSessions()
        {
            var sessions = new List<SessionInfo>();
            string basePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".claude", "projects"
            );
            if (!Directory.Exists(basePath)) return sessions;

            foreach (var projectDir in Directory.GetDirectories(basePath))
            {
                // Session JSONL files live directly in the project directory
                var jsonlFiles = Directory.GetFiles(projectDir, "*.jsonl");
                foreach (var f in jsonlFiles)
                {
                    var info = new FileInfo(f);
                    sessions.Add(new SessionInfo
                    {
                        filePath = f,
                        projectName = Path.GetFileName(projectDir),
                        sessionId = Path.GetFileNameWithoutExtension(f),
                        lastModified = info.LastWriteTime,
                        sizeBytes = info.Length
                    });
                }
            }
            sessions.Sort((a, b) => b.lastModified.CompareTo(a.lastModified));
            return sessions;
        }
    }

    [Serializable]
    public class SessionInfo
    {
        public string filePath;
        public string projectName;
        public string sessionId;
        public DateTime lastModified;
        public long sizeBytes;
    }
}
