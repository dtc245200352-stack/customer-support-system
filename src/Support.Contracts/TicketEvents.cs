using Support.Domain;

namespace Support.Contracts;

// Draft v1 contracts; RabbitMQ serialization and consumers are a later milestone.
public sealed record TicketCreatedV1(
    Guid EventId, Guid TicketId, Guid RequesterId,
    TicketCategory Category, TicketPriority Priority, DateTimeOffset OccurredAt);

public sealed record TicketChangedV1(
    Guid EventId, Guid TicketId, Guid RequesterId,
    TicketStatus Status, Guid? AssigneeId, Guid? TeamId,
    long Version, DateTimeOffset OccurredAt);
