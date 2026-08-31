namespace Identity.Domain.Entities;

public class Policy
{
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
