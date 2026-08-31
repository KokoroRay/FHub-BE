using System;

namespace Profile.Domain.Entities;

public class MentorshipRequest
{
    public int MentorshipRequestId { get; set; }
    public int SenderProfileId { get; set; }
    public int ReceiverProfileId { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }

    public virtual UserProfile? SenderProfile { get; set; }
    public virtual UserProfile? ReceiverProfile { get; set; }
}
