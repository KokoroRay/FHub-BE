using System;

namespace Academic.Taxonomy.Domain.Entities;

public class CourseTopic
{
    public int CourseTopicId { get; set; }
    public int CourseNodeId { get; set; }
    public int TopicId { get; set; }
    public bool IsCore { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual CourseNode? CourseNode { get; set; }
    public virtual Topic? Topic { get; set; }
}
