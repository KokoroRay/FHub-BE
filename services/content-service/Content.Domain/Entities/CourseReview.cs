namespace Content.Domain.Entities;

public class CourseReview
{
    public long CourseReviewId { get; set; }
    public long AuthorUserId { get; set; }
    public long CourseId { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }
    public string SemesterCode { get; set; } = string.Empty;
    public short AcademicYear { get; set; }
    public short OverallRating { get; set; }
    public short DifficultyRating { get; set; }
    public short WorkloadRating { get; set; }
    public decimal? WorkloadHoursPerWeek { get; set; }
    public string? ReviewContent { get; set; }
    public string? SurvivalTips { get; set; }
    public bool IsAnonymous { get; set; } = false;
    public bool IsPinned { get; set; } = false;
    public string Status { get; set; } = "PUBLISHED";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
}
