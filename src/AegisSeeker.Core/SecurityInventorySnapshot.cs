namespace AegisSeeker.Core;

public sealed record SecurityInventorySnapshot(
    DateTimeOffset CapturedAt,
    IReadOnlyList<SecurityPostureItem> Posture,
    IReadOnlyList<ProcessConnection> Connections,
    string ConnectionCollectionNote);
