using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UT_WMSDotnet.Models;

public class CorpuAssetAssignment
{
    [Key]
    public int id { get; set; }

    public int corpu_asset_id { get; set; }

    public int? user_id { get; set; }

    [StringLength(255)]
    public string? custom_user_name { get; set; }

    public int assigned_by_user_id { get; set; }

    public DateTime assigned_at { get; set; } = DateTime.UtcNow;

    public DateTime? expected_return_date { get; set; }

    public DateTime? returned_at { get; set; }

    [StringLength(50)]
    public string initial_condition { get; set; } = "BAIK";

    [StringLength(50)]
    public string? final_condition { get; set; }

    [Column(TypeName = "text")]
    public string? notes { get; set; }

    [StringLength(50)]
    public string status { get; set; } = "ACTIVE"; // ACTIVE, RETURNED

    // Relasi
    [ForeignKey("corpu_asset_id")]
    public virtual CorpuAsset? CorpuAsset { get; set; }

    [ForeignKey("user_id")]
    public virtual User? User { get; set; }

    [ForeignKey("assigned_by_user_id")]
    public virtual User? AssignedBy { get; set; }
}
