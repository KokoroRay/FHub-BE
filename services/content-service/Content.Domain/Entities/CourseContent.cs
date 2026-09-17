using System;
using System.Collections.Generic;

namespace Content.Domain.Entities;

public class CourseContent
{
    public int CourseContentId { get; set; }
    public int CourseNodeId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
    public virtual ICollection<Article> Articles { get; set; } = new List<Article>();
    public virtual ICollection<StudyMaterial> StudyMaterials { get; set; } = new List<StudyMaterial>();
    public virtual ICollection<CourseEvaluation> CourseEvaluations { get; set; } = new List<CourseEvaluation>();
    public virtual ICollection<Workflow> Workflows { get; set; } = new List<Workflow>();
}
