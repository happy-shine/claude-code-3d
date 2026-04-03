using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Parsers
{
    public static class ClaudeCodeMapper
    {
        /// <summary>
        /// Maps a single JSONL line to zero or more VisualizationEvents.
        /// A single JSONL line may produce multiple events (e.g., tool_use + LLMTurn).
        /// </summary>
        public static List<VisualizationEvent> MapToEvents(JObject json)
        {
            var events = new List<VisualizationEvent>();
            string type = json["type"]?.ToString();
            string timestamp = json["timestamp"]?.ToString()
                ?? System.DateTime.UtcNow.ToString("o");

            switch (type)
            {
                case "assistant":
                    MapAssistantMessage(json, timestamp, events);
                    break;
                case "user":
                    MapUserMessage(json, timestamp, events);
                    break;
                case "result":
                    MapResultMessage(json, timestamp, events);
                    break;
                case "system":
                    MapSystemMessage(json, timestamp, events);
                    break;
                case "progress":
                    MapProgressMessage(json, timestamp, events);
                    break;
                // Skip file-history-snapshot, summary, and any other unknown types
            }

            return events;
        }

        /// <summary>
        /// Legacy single-event API for backward compatibility.
        /// Returns the first event or null.
        /// </summary>
        public static VisualizationEvent MapToEvent(JObject json)
        {
            var events = MapToEvents(json);
            return events.Count > 0 ? events[0] : null;
        }

        static void MapAssistantMessage(JObject json, string ts, List<VisualizationEvent> events)
        {
            var message = json["message"];
            if (message == null) return;

            var content = message["content"] as JArray;
            if (content != null)
            {
                foreach (var block in content)
                {
                    // Skip non-object entries (shouldn't happen in assistant, but be safe)
                    if (block.Type != JTokenType.Object) continue;

                    string blockType = block["type"]?.ToString();

                    if (blockType == "tool_use")
                    {
                        string toolName = block["name"]?.ToString();

                        if (toolName == "Agent" || toolName == "dispatch_agent")
                        {
                            var input = block["input"];
                            events.Add(new VisualizationEvent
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
                            });
                            continue;
                        }

                        if (toolName == "SendMessage")
                        {
                            events.Add(new VisualizationEvent
                            {
                                type = VizEventType.MessageSend,
                                timestamp = ts,
                                agentId = block["input"]?["to"]?.ToString(),
                                data = new EventData
                                {
                                    messageContent = block["input"]?["message"]?.ToString()
                                }
                            });
                            continue;
                        }

                        events.Add(new VisualizationEvent
                        {
                            type = VizEventType.ToolStart,
                            timestamp = ts,
                            data = new EventData
                            {
                                toolName = toolName,
                                toolUseId = block["id"]?.ToString(),
                                toolInput = block["input"]?.ToString()
                            }
                        });
                    }
                    // Skip "thinking", "text", and other block types
                }
            }

            // Always emit an LLMTurn event if usage data is present,
            // regardless of whether tool_use blocks were found.
            var usage = message["usage"];
            if (usage != null)
            {
                int inputTokens = usage["input_tokens"]?.Value<int>() ?? 0;
                int outputTokens = usage["output_tokens"]?.Value<int>() ?? 0;
                int cacheCreation = usage["cache_creation_input_tokens"]?.Value<int>() ?? 0;
                int cacheRead = usage["cache_read_input_tokens"]?.Value<int>() ?? 0;

                events.Add(new VisualizationEvent
                {
                    type = VizEventType.LLMTurn,
                    timestamp = ts,
                    data = new EventData
                    {
                        inputTokens = inputTokens + cacheCreation + cacheRead,
                        outputTokens = outputTokens
                    }
                });
            }
        }

        static void MapUserMessage(JObject json, string ts, List<VisualizationEvent> events)
        {
            var message = json["message"];
            if (message == null) return;

            var contentToken = message["content"];
            if (contentToken == null) return;

            // content can be a plain string (user typed text) or an array
            if (contentToken.Type == JTokenType.String)
            {
                // Plain text user message - skip for now (no viz event needed)
                return;
            }

            var content = contentToken as JArray;
            if (content == null) return;

            foreach (var block in content)
            {
                // Content array items can be strings (individual chars from streaming)
                // or objects (tool_result, tool_reference, etc.)
                if (block.Type == JTokenType.String)
                    continue;

                if (block.Type != JTokenType.Object)
                    continue;

                if (block["type"]?.ToString() == "tool_result")
                {
                    // Extract the tool result content - can be a string or nested array
                    string resultContent = null;
                    var toolContent = block["content"];
                    if (toolContent != null)
                    {
                        if (toolContent.Type == JTokenType.String)
                            resultContent = toolContent.ToString();
                        else
                            resultContent = toolContent.ToString(Newtonsoft.Json.Formatting.None);
                    }

                    bool isError = block["is_error"]?.Value<bool>() ?? false;

                    events.Add(new VisualizationEvent
                    {
                        type = VizEventType.ToolEnd,
                        timestamp = ts,
                        data = new EventData
                        {
                            toolUseId = block["tool_use_id"]?.ToString(),
                            toolResult = resultContent,
                            errorType = isError ? "tool_error" : null,
                            errorMessage = isError ? resultContent : null
                        }
                    });
                }
            }
        }

        static void MapResultMessage(JObject json, string ts, List<VisualizationEvent> events)
        {
            string subtype = json["subtype"]?.ToString();
            if (subtype != null && subtype.StartsWith("error"))
            {
                events.Add(new VisualizationEvent
                {
                    type = VizEventType.Error,
                    timestamp = ts,
                    data = new EventData
                    {
                        errorType = subtype,
                        errorMessage = json["error"]?.ToString()
                    }
                });
                return;
            }

            events.Add(new VisualizationEvent
            {
                type = VizEventType.SessionEnd,
                timestamp = ts,
                data = new EventData
                {
                    turnNumber = json["num_turns"]?.Value<int>() ?? 0
                }
            });
        }

        static void MapSystemMessage(JObject json, string ts, List<VisualizationEvent> events)
        {
            string subtype = json["subtype"]?.ToString();

            if (subtype == "compact_boundary")
            {
                var meta = json["compact_metadata"];
                events.Add(new VisualizationEvent
                {
                    type = VizEventType.ContextCompact,
                    timestamp = ts,
                    data = new EventData
                    {
                        compactTrigger = meta?["trigger"]?.ToString(),
                        preTokens = meta?["pre_tokens"]?.Value<int>() ?? 0
                    }
                });
            }
        }

        static void MapProgressMessage(JObject json, string ts, List<VisualizationEvent> events)
        {
            var progressData = json["data"];
            string progressType = progressData?["type"]?.ToString();

            if (progressType == "tool_progress")
            {
                events.Add(new VisualizationEvent
                {
                    type = VizEventType.ToolStart,
                    timestamp = ts,
                    data = new EventData
                    {
                        toolName = progressData?["tool_name"]?.ToString(),
                        toolUseId = progressData?["tool_use_id"]?.ToString(),
                        elapsedSeconds = progressData?["elapsed_time_seconds"]?.Value<float>() ?? 0
                    }
                });
            }
        }
    }
}
