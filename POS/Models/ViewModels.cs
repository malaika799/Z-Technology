using POS.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace POS.ViewModels
{
    public class POSViewModel
    {
        public List<ProductViewModel> Products { get; set; }
        public List<CategoryViewModel> Categories { get; set; }
        public List<StoreViewModel> Stores { get; set; }
        public List<CartItemViewModel> CartItems { get; set; }

        public List<CustomersViewModel> Customers { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }

    public class ProductUpsertVM
    {
        public Products Product { get; set; } = new();
        public List<ProductSupplierPrice> SupplierPrices { get; set; } = new();
    }

    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public decimal Stock { get; set; }
        public string Code { get; set; }
        public string Unit { get; set; }
    }

    public class CategoryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class StoreViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class CustomersViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string phone { get; set; }
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string SerialNumber { get; set; }
        public string Code { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public decimal Discount { get; set; }
        public decimal Tax { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class HeldInvoiceViewModel
    {
        public List<CartItemViewModel> CartItems { get; set; }
        public StoreDetailsViewModel StoreDetails { get; set; }
        public CustomerDetailsViewModel CustomerDetails { get; set; } // Added property
    }

    public class StoreDetailsViewModel
    {
        public string StoreId { get; set; }
        public string StoreName { get; set; }
    }


    public class ImportProductViewModel
    {
        [Required]
        public IFormFile CsvFile { get; set; }
    }

    public class SaleViewModel
    {
        public int CustomerId { get; set; }
        public int StoreId { get; set; }
        public decimal OrderTax { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalCost { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Balance { get; set; }
        public string PaymentType { get; set; }
        public string Note { get; set; }
    }

    public class CustomerDetailsViewModel
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
    }


    public class ThermalInvoiceViewModel
    {
        public int SaleID { get; set; }
        public string CustomerName { get; set; }
        public string StoreName { get; set; }
        public DateTime SaleDate { get; set; }
        public List<CartItemViewModel> CartItems { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }

    public class StockReportPdfViewModel
    {
        public int StoreId { get; set; }
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public IEnumerable<StockReportItem> ReportData { get; set; }
    }

    public class StockReportItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Code { get; set; }
        public string Category { get; set; }
        public string Unit { get; set; }
        public decimal AvailableQuantity { get; set; }
        public string Location { get; set; }
    }

    public class ManageRolePermissionVM
    {
        public string RoleId { get; set; }
        public string RoleName { get; set; }
        public List<PermissionCheckboxItem> PermissionCheckboxes { get; set; }
    }

    public class PermissionCheckboxItem
    {
        public int PermissionId { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public bool IsAssigned { get; set; }
    }

    public class RoleCreateViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Role Name")]
        public string Name { get; set; }
    }

    public class PermissionCreateViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Permission Name (e.g. CanViewDashboard)")]
        public string Name { get; set; }

        [StringLength(200)]
        [Display(Name = "Display Name (Human-Readable)")]
        public string DisplayName { get; set; }
    }

    /// <summary>
    /// DTO for returning supplier-price comparisons to the client.
    /// </summary>
    public class CostComparisonDto
    {
        public string Supplier { get; set; } = default!;
        public decimal Cost { get; set; }
        public string? Currency { get; set; }
        public int? MinimumOrderQuantity { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
