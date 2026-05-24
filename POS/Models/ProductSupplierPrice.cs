using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace POS.Models
{
    /// <summary>
    /// Stores the purchase-cost (or negotiated price) that a specific supplier offers for a specific product.
    /// </summary>
    public class ProductSupplierPrice
    {
        // ---------- Primary Key ----------
        [Key]
        public int Id { get; set; }

        // ---------- Foreign Keys ----------
        [Required]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [ValidateNever]
        public Products Product { get; set; }

        [Required]
        [Display(Name = "Supplier")]
        public int SupplierId { get; set; }

        [ValidateNever]
        public Supplier Supplier { get; set; }

        // ---------- Pricing ----------
        [Required]
        [Display(Name = "Supplier Cost")]
        [Range(0, double.MaxValue, ErrorMessage = "Please enter a valid cost")]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Cost { get; set; } = 0;

        // ---------- Optional Extras ----------
        [Display(Name = "Currency")]
        [MaxLength(10)]
        public string? Currency { get; set; }          // e.g., USD, EUR

        [Display(Name = "MOQ")]
        [Range(0, int.MaxValue, ErrorMessage = "Please enter a valid MOQ")]
        public int? MinimumOrderQuantity { get; set; } // If your workflow needs it

        [Display(Name = "Last Updated")]
        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }
}
