namespace Academic.Taxonomy.Domain.Entities;

public class Major
{
    public int MajorId { get; set; }
    public int CampusId { get; set; }
    public string MajorName { get; set; } = string.Empty;

    public virtual Campus? Campus { get; set; }
}
