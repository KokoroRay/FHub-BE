using System;
using System.Collections.Generic;

namespace Academic.Taxonomy.Domain.Entities;

public class Campus
{
    public int CampusId { get; set; }
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<CampusMajor> CampusMajors { get; set; } = new List<CampusMajor>();
}
