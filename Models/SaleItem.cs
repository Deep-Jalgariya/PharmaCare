using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmacyManagementSystem.Models
{
    public class SaleItem
    {
        [Key]
        public int SaleItemId { get; set; }
        
        public int SaleId { get; set; }
        public int MedicineId { get; set; }
        
        public int Quantity { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; } // MRP at time of sale
        
        [Column(TypeName = "decimal(5,2)")]
        public decimal GST { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalPrice { get; set; }
        
        // Navigation properties
        [ForeignKey("SaleId")]
        public virtual Sale Sale { get; set; } = null!;
        
        [ForeignKey("MedicineId")]
        public virtual Medicine Medicine { get; set; } = null!;
    }
}