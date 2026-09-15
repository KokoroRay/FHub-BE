using System;

namespace Academic.Taxonomy.Domain.Entities;

public class CampusMajor
{
    public int CampusMajorId { get; set; }
    public int CampusId { get; set; }
    public int MajorId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual Campus? Campus { get; set; }
    public virtual Major? Major { get; set; }
}
