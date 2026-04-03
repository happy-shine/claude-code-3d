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

            var content = message["content"] as JArray;
            if (content != null)
            {
                foreach (var block in content)
                {
                    if (block["type"]?.ToString() == "tool_use")
                    {
                        string toolName = block["name"]?.ToString();

                        if (toolName == "Agent" || toolName == "dispatch_agent")
                        {
                            var input = block["input"];
                            return new VisualizationEvent
                            {
                                type = VizEventType.AgentSpawn,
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

                        if (toolName == "SendMessage")
                        {
                            return new VisualizationEvent
                            {
                                type = VizEventType.MessageSend,
                                timestamp = ts,
                                agentId = block["input"]?["to"]?.ToString(),
                                data = new EventData
                                {
                                    messageContent = block["input"]?["message"]?.ToString()
                                }
                            };
                        }

                        return new VisualizationEvent
                        {
                            type = VizEventType.ToolStart,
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

            var usage = message["usage"];
            if (usage != null)
            {
                return new VisualizationEvent
                {
                    type = VizEventType.LLMTurn,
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
                            type = VizEventType.ToolEnd,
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
                    type = VizEventType.Error,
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
                type = VizEventType.SessionEnd,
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
                    type = VizEventType.ContextCompact,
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
                    type = VizEventType.ToolStart,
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
