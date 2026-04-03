using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ClaudeCode3D.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum VizEventType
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
        public VizEventType type;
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
        public string status;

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
        public string compactTrigger;
        public int preTokens;

        // File
        public string filePath;
        public string fileOperation;

        // Message
        public string messageContent;
    }
}
