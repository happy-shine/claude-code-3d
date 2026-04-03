using UnityEngine;

namespace ClaudeCode3D.Agents
{
    public static class AgentAppearance
    {
        public struct AppearanceConfig
        {
            public Color bodyColor;
            public Color accentColor;
            public string label;
        }

        public static AppearanceConfig GetConfig(string agentType)
        {
            switch (agentType?.ToLower())
            {
                case "coordinator":
                    return new AppearanceConfig { bodyColor = new Color(0.2f, 0.2f, 0.3f), accentColor = new Color(0.8f, 0.2f, 0.2f), label = "Coordinator" };
                case "explore":
                    return new AppearanceConfig { bodyColor = new Color(0.3f, 0.5f, 0.8f), accentColor = new Color(0.9f, 0.9f, 0.3f), label = "Explorer" };
                case "plan":
                    return new AppearanceConfig { bodyColor = new Color(0.4f, 0.7f, 0.4f), accentColor = new Color(0.9f, 0.9f, 0.9f), label = "Planner" };
                case "code-reviewer":
                case "superpowers:code-reviewer":
                    return new AppearanceConfig { bodyColor = new Color(0.7f, 0.3f, 0.3f), accentColor = new Color(0.9f, 0.9f, 0.9f), label = "Reviewer" };
                case "test-runner":
                    return new AppearanceConfig { bodyColor = new Color(0.8f, 0.6f, 0.2f), accentColor = new Color(0.3f, 0.3f, 0.3f), label = "Tester" };
                default:
                    return new AppearanceConfig { bodyColor = new Color(0.4f, 0.5f, 0.7f), accentColor = new Color(0.7f, 0.7f, 0.7f), label = agentType ?? "Worker" };
            }
        }
    }
}
