using System;
using System.Collections.Generic;

namespace Academic.Taxonomy.Domain.Entities;

public class CourseNode
{
    public int CourseNodeId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Credits { get; set; } = 3;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<MajorCourse> MajorCourses { get; set; } = new List<MajorCourse>();
    public virtual ICollection<CourseTopic> CourseTopics { get; set; } = new List<CourseTopic>();
}
