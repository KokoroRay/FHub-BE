namespace Content.Domain.Entities;

// Thực thể từng bước cụ thể trong một quy trình (Workflow) theo số thứ tự StepNumber
public class WorkflowStep
{
    public long WorkflowStepId { get; set; }
    public long WorkflowId { get; set; }
    public int StepNumber { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? MediaUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Workflow Workflow { get; set; } = null!;
}
