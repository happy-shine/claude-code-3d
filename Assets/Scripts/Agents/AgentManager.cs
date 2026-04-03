using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Agents
{
    public class AgentManager : MonoBehaviour
    {
        public static AgentManager Instance { get; private set; }

        readonly Dictionary<string, AgentController> agents = new();
        EventBridge eventBridge;

        // Default agent for non-team mode
        const string MainAgentId = "main";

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
            switch (evt.type)
            {
                case VizEventType.AgentSpawn:
                    SpawnAgent(evt.agentId ?? MainAgentId, evt.agentType ?? "general-purpose", evt.data?.description);
                    break;

                case VizEventType.AgentComplete:
                    if (agents.TryGetValue(evt.agentId ?? MainAgentId, out var completedAgent))
                    {
                        completedAgent.StateMachine.TransitionTo(AgentState.Completed);
                        DeskManager.Instance?.RetireDesk(evt.agentId ?? MainAgentId);
                    }
                    break;

                case VizEventType.AgentKill:
                    if (agents.TryGetValue(evt.agentId ?? MainAgentId, out var killedAgent))
                    {
                        killedAgent.StateMachine.TransitionTo(AgentState.Killed);
                        DeskManager.Instance?.RetireDesk(evt.agentId ?? MainAgentId);
                        agents.Remove(evt.agentId ?? MainAgentId);
                    }
                    break;

                case VizEventType.ToolStart:
                    var toolAgent = GetOrCreateAgent(evt.agentId);
                    toolAgent.StateMachine.TransitionTo(AgentState.UsingTool);
                    toolAgent.CurrentToolName = evt.data?.toolName;
                    break;

                case VizEventType.ToolEnd:
                    var endAgent = GetOrCreateAgent(evt.agentId);
                    endAgent.StateMachine.TransitionTo(AgentState.Working);
                    endAgent.CurrentToolName = null;
                    endAgent.MoveToDesk();
                    break;

                case VizEventType.LLMTurn:
                    GetOrCreateAgent(evt.agentId).StateMachine.TransitionTo(AgentState.Working);
                    break;

                case VizEventType.Error:
                    GetOrCreateAgent(evt.agentId).StateMachine.TransitionTo(AgentState.Error);
                    break;

                case VizEventType.ContextCompact:
                    GetOrCreateAgent(evt.agentId).StateMachine.TransitionTo(AgentState.Compacting);
                    break;

                case VizEventType.MessageSend:
                    if (agents.TryGetValue(evt.agentId ?? MainAgentId, out var msgAgent))
                        msgAgent.StateMachine.TransitionTo(AgentState.ReceivingTask);
                    break;

                case VizEventType.SessionStart:
                    SpawnAgent(MainAgentId, "coordinator", "Main Session");
                    break;
            }
        }

        AgentController GetOrCreateAgent(string agentId)
        {
            agentId ??= MainAgentId;
            if (!agents.TryGetValue(agentId, out var agent))
                agent = SpawnAgent(agentId, "general-purpose", null);
            return agent;
        }

        AgentController SpawnAgent(string agentId, string agentType, string description)
        {
            if (agents.ContainsKey(agentId))
                return agents[agentId];

            var obj = new GameObject();
            var controller = obj.AddComponent<AgentController>();
            controller.Initialize(agentId, agentType);

            // Assign desk
            var desk = DeskManager.Instance?.SpawnDesk(agentId, agentType);
            controller.AssignedDesk = desk;

            if (desk != null)
                controller.transform.position = desk.seatPosition;

            agents[agentId] = controller;
            Debug.Log($"[AgentManager] Spawned agent {agentId} ({agentType})");
            return controller;
        }

        public AgentController GetAgent(string agentId) =>
            agents.TryGetValue(agentId ?? MainAgentId, out var a) ? a : null;

        public IEnumerable<AgentController> AllAgents => agents.Values;

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }
}
