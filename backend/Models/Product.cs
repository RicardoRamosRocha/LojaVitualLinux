using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LojaVirtual.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        [DisplayFormat(DataFormatString = "{0:F2}")]
        public decimal Price { get; set; }

        public string? SupplierReference { get; set; }

        public string? Barcode { get; set; }

        public string? SupplierName { get; set; }

        [DisplayFormat(DataFormatString = "{0:F2}")]
        public decimal SupplierReferencePrice { get; set; }

        public bool IsAvailable { get; set; } = true;

        [NotMapped]
        public decimal CalculatedCommercialCost => Math.Round(SupplierReferencePrice * 0.70m, 2, MidpointRounding.AwayFromZero);

        [NotMapped]
        public decimal GrossMargin => Math.Round(Price - CalculatedCommercialCost, 2, MidpointRounding.AwayFromZero);

        [NotMapped]
        public decimal GrossMarginPercentage => Price <= 0 ? 0 : Math.Round(GrossMargin / Price * 100m, 2, MidpointRounding.AwayFromZero);

        public int Stock { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsFeatured { get; set; } = false;

        public bool IsNewCollection { get; set; } = false;

        public bool IsBestSeller { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // COMPATIBILIDADE TEMPORÁRIA
        public string? ImageUrl { get; set; }

        public string? VideoUrl { get; set; }

        public int? CategoryId { get; set; } 

         public Category? Category { get; set; }

        // GALERIA
        public ICollection<ProductMedia> ProductMedias { get; set; }
            = new List<ProductMedia>();

        public ICollection<OrderItem> OrderItems { get; set; }
          = new List<OrderItem>();
         
    }
}
