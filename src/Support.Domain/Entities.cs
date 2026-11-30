namespace Support.Domain;

public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public Guid RequesterId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public Guid? TeamId { get; set; }
    public Guid? AssigneeId { get; set; }
    public long Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Team
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public TicketCategory Category { get; set; }
}

public sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
}

public sealed class TicketHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorType { get; set; } = "User";
    public string Action { get; set; } = "Created";
    public TicketStatus? OldStatus { get; set; }
    public TicketStatus NewStatus { get; set; }
    public Guid? OldTeamId { get; set; }
    public Guid? NewTeamId { get; set; }
    public Guid? OldAssigneeId { get; set; }
    public Guid? NewAssigneeId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
}

public sealed class ProcessedMessage
{
    public string ConsumerName { get; set; } = "";
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
