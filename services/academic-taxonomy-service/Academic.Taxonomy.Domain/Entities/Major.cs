using System;
using System.Collections.Generic;

namespace Academic.Taxonomy.Domain.Entities;

public class Major
{
    public int MajorId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string MajorName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<CampusMajor> CampusMajors { get; set; } = new List<CampusMajor>();
    public virtual ICollection<MajorCourse> MajorCourses { get; set; } = new List<MajorCourse>();
}
