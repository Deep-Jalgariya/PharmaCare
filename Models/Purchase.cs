using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmacyManagementSystem.Models
{
    public class Purchase
    {
        [Key]
        public int PurchaseId { get; set; }
        
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        
        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }
        
        [StringLength(100)]
        public string SupplierName { get; set; } = string.Empty;
        
        [StringLength(50)]
        public string InvoiceNumber { get; set; } = string.Empty;
        
        public string? Notes { get; set; }
        
        // Navigation properties
        public virtual ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
    }
}