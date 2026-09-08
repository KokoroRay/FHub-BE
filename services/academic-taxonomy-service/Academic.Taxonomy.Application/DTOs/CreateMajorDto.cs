using System.ComponentModel.DataAnnotations;

namespace Academic.Taxonomy.Application.DTOs;

public class CreateMajorDto
{
    [Required]
    public int CampusId { get; set; }

    [Required]
    [MaxLength(255)]
    public string MajorName { get; set; } = string.Empty;
}
