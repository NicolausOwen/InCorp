using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UT_WMSDotnet.Models;

public class CorpuAsset
{
    [Key]
    public int id { get; set; }

    [Required]
    [StringLength(100)]
    public string asset_code { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    public string name { get; set; } = string.Empty;

    [Column(TypeName = "text")]
    public string? description { get; set; }

    public int? category_id { get; set; }

    public int? location_id { get; set; }

    [StringLength(50)]
    public string condition { get; set; } = "BAIK"; // BAIK, RUSAK_RINGAN, RUSAK_BERAT

    [StringLength(50)]
    public string status { get; set; } = "TERSEDIA"; // TERSEDIA, DIPINJAMKAN, MAINTENANCE

    [StringLength(255)]
    public string? image { get; set; }

    public DateTime created_at { get; set; } = DateTime.UtcNow;

    public DateTime updated_at { get; set; } = DateTime.UtcNow;

    // Relasi
    [ForeignKey("category_id")]
    public virtual Category? Category { get; set; }

    [ForeignKey("location_id")]
    public virtual Location? Location { get; set; }

    public virtual ICollection<CorpuAssetAssignment> Assignments { get; set; } = new List<CorpuAssetAssignment>();
}
