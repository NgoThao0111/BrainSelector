namespace BrainSystem.Runtime
{
    public interface IAgentExecutor
    {
        bool IsExecuting { get; }
        void Execute(ActionCommand command, AgentState state);
    }
}
