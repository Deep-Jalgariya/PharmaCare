using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmacyManagementSystem.Models
{
    public class Medicine
    {
        [Key]
        public int MedicineId { get; set; }
        
        [Required]
        [StringLength(200)]
        public string MedicineName { get; set; } = string.Empty;
        
        [Required]
        [StringLength(50)]
        public string Category { get; set; } = string.Empty; // Tablet, Syrup, Injection, Cream
        
        [Required]
        [StringLength(100)]
        public string CompanyName { get; set; } = string.Empty;
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal PurchasePrice { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal MRP { get; set; }
        
        [Column(TypeName = "decimal(5,2)")]
        public decimal GSTPercent { get; set; }
        
        public int Quantity { get; set; }
        
        public DateTime ExpiryDate { get; set; }
        
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
        
        // Navigation properties
        public virtual ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
        public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
        
        // Computed properties
        [NotMapped]
        public bool IsExpired => ExpiryDate < DateTime.Now;
        
        [NotMapped]
        public bool IsExpiringSoon => ExpiryDate <= DateTime.Now.AddDays(30) && ExpiryDate > DateTime.Now;
        
        [NotMapped]
        public bool IsLowStock => Quantity < 10;
        
        [NotMapped]
        public decimal ProfitMargin => MRP > 0 ? ((MRP - PurchasePrice) / MRP) * 100 : 0;
        
        [NotMapped]
        public decimal ProfitAmount => MRP - PurchasePrice;
    }
}