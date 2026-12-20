using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace UT_WMSDotnet.ViewModels;

public class TransactionItemViewModel
{
    [Required(ErrorMessage = "SKU wajib diisi.")]
    public string sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kuantitas wajib diisi.")]
    [Range(1, 1000, ErrorMessage = "Kuantitas harus antara 1 dan 1000.")]
    public int quantity { get; set; }

    [RegularExpression("^(BORROW|GIVEAWAY)$", ErrorMessage = "Tipe request tidak valid.")]
    public string? request_type { get; set; }

    [Range(1, 365, ErrorMessage = "Durasi peminjaman harus antara 1 dan 365 hari.")]
    public int? borrow_duration_days { get; set; }

    public DateTime? borrow_start_date { get; set; }
    public DateTime? expected_return_date { get; set; }
    public DateTime? pickup_date { get; set; }

    public int? product_variant_id { get; set; }
}

public class TransactionRequestViewModel
{
    [Required(ErrorMessage = "Tipe transaksi wajib diisi.")]
    [RegularExpression("^(IN|OUT)$", ErrorMessage = "Tipe transaksi harus IN atau OUT.")]
    public string type { get; set; } = string.Empty;

    public string? notes { get; set; }

    public List<TransactionItemViewModel>? items { get; set; }

    // Fallback if items not provided (single item request)
    public string? sku { get; set; }
    public int? quantity { get; set; }
    public string? request_type { get; set; }
    public int? product_variant_id { get; set; }

    // Applicant info
    [StringLength(255)]
    public string? applicant_name { get; set; }

    [StringLength(50)]
    public string? applicant_nrp { get; set; }

    public int? division_id { get; set; }

    // Required for OUT type
    [StringLength(255)]
    public string? event_name { get; set; }

    public DateTime? event_date { get; set; }

    public DateTime? event_end_date { get; set; }

    // Transaction-level borrow dates (shared across all BORROW items)
    public DateTime? borrow_start_date { get; set; }
    public DateTime? borrow_end_date { get; set; }

    // Transaction-level giveaway pickup date (shared across all GIVEAWAY items)
    public DateTime? giveaway_pickup_date { get; set; }

    [StringLength(500)]
    public string? documentation_link { get; set; }
}

public class ReturnItemViewModel
{
    [Required]
    public int transaction_id { get; set; }

    public int qty_baik { get; set; } = 0;
    public int qty_rusak { get; set; } = 0;
    public int qty_hilang { get; set; } = 0;

    public int TotalQuantity => qty_baik + qty_rusak + qty_hilang;

    public IFormFile? return_photo { get; set; }
    public Microsoft.AspNetCore.Components.Forms.IBrowserFile? return_photo_browser { get; set; }

    [StringLength(1000)]
    public string? reason_rusak { get; set; }

    [StringLength(1000)]
    public string? reason_hilang { get; set; }
}
