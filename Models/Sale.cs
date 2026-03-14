using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmacyManagementSystem.Models
{
    public class Sale
    {
        [Key]
        public int SaleId { get; set; }
        
        [Required]
        [StringLength(50)]
        public string BillNumber { get; set; } = string.Empty;
        
        public DateTime SaleDate { get; set; } = DateTime.Now;
        
        [Column(TypeName = "decimal(12,2)")]
        public decimal TotalAmount { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal GSTAmount { get; set; }
        
        [Column(TypeName = "decimal(12,2)")]
        public decimal NetAmount { get; set; }
        
        public int UserId { get; set; }
        
        [StringLength(100)]
        public string? CustomerName { get; set; }
        
        [StringLength(15)]
        public string? CustomerPhone { get; set; }
        
        public string? Notes { get; set; }
        
        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
        
        public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    }
}