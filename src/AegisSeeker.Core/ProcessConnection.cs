namespace AegisSeeker.Core;

public enum ConnectionProtocol
{
    Tcp,
    Udp
}

public enum ConnectionDirection
{
    Listening,
    IncomingAttempt,
    OutgoingAttempt,
    EstablishedDirectionUnknown,
    DirectionUnknown
}

public enum TcpConnectionState
{
    Closed = 1,
    Listen = 2,
    SynSent = 3,
    SynReceived = 4,
    Established = 5,
    FinWait1 = 6,
    FinWait2 = 7,
    CloseWait = 8,
    Closing = 9,
    LastAck = 10,
    TimeWait = 11,
    DeleteTcb = 12
}

public sealed record ProcessConnection(
    DateTimeOffset ObservedAt,
    string ProcessName,
    int ProcessId,
    ConnectionProtocol Protocol,
    ConnectionDirection Direction,
    string LocalEndpoint,
    string RemoteEndpoint,
    string State,
    string DirectionNote)
{
    public string? ExecutablePath { get; init; }

    public string? FileCompany { get; init; }

    public DateTimeOffset? ProcessStartedAt { get; init; }

    public string DirectionLabel => Direction switch
    {
        ConnectionDirection.Listening => "Listening",
        ConnectionDirection.IncomingAttempt => "Incoming attempt",
        ConnectionDirection.OutgoingAttempt => "Outgoing attempt",
        ConnectionDirection.EstablishedDirectionUnknown => "Established (direction unknown)",
        _ => "Direction unknown"
    };

    public string StateLabel => State switch
    {
        nameof(TcpConnectionState.Listen) => "Listening",
        nameof(TcpConnectionState.SynSent) => "SYN sent",
        nameof(TcpConnectionState.SynReceived) => "SYN received",
        nameof(TcpConnectionState.Established) => "Established",
        nameof(TcpConnectionState.FinWait1) => "Closing (FIN wait)",
        nameof(TcpConnectionState.FinWait2) => "Closing (FIN wait 2)",
        nameof(TcpConnectionState.CloseWait) => "Close wait",
        nameof(TcpConnectionState.Closing) => "Closing",
        nameof(TcpConnectionState.LastAck) => "Last acknowledgement",
        nameof(TcpConnectionState.TimeWait) => "Time wait",
        nameof(TcpConnectionState.DeleteTcb) => "Removing",
        nameof(TcpConnectionState.Closed) => "Closed",
        _ => State
    };
}
