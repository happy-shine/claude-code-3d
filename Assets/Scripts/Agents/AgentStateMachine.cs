using System;

namespace ClaudeCode3D.Agents
{
    public enum AgentState
    {
        Idle,
        Working,
        UsingTool,
        Reporting,
        ReceivingTask,
        Compacting,
        Error,
        Completed,
        Killed
    }

    public class AgentStateMachine
    {
        public AgentState Current { get; private set; } = AgentState.Idle;
        public event Action<AgentState, AgentState> OnStateChanged;

        public void TransitionTo(AgentState newState)
        {
            if (Current == newState) return;
            var old = Current;
            Current = newState;
            OnStateChanged?.Invoke(old, newState);
        }
    }
}
