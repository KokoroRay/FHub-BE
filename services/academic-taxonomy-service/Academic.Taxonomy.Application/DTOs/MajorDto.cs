namespace Academic.Taxonomy.Application.DTOs;

public class MajorDto
{
    public int MajorId { get; set; }
    public int CampusId { get; set; }
    public string MajorName { get; set; } = string.Empty;
    public string? CampusName { get; set; }
}
