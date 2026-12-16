namespace AegisSeeker.Core;

public enum LocalAssistantAvailabilityState
{
    Ready,
    RuntimeUnavailable,
    ModelNotInstalled,
    ServiceError
}

public sealed record LocalAssistantAvailability(
    LocalAssistantAvailabilityState State,
    string Message)
{
    public bool IsReady => State == LocalAssistantAvailabilityState.Ready;
}

public sealed record LocalAssistantReply(
    bool Succeeded,
    string Message,
    string? Answer);

public sealed record LocalAssistantTurn(string Role, string Content);
