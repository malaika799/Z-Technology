using System.ComponentModel.DataAnnotations;
using System.Xml.Linq;

namespace POS.Models
{
    public class Supplier
    {
        [Key] // Primary Key for the supplier table
        public int Id { get; set; }

        [Display(Name = "Supplier Name")]
        [Required(ErrorMessage = "Supplier Name is required")]
        [StringLength(100, ErrorMessage = "Supplier Name can't exceed 100 characters.")]
        public string Name { get; set; }

        [Display(Name = "Email Address")]
        [Required(ErrorMessage = "Email Address is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        [StringLength(100, ErrorMessage = "Email can't exceed 100 characters.")]
        public string Email { get; set; }

        [Display(Name = "Phone Number")]
        [Required(ErrorMessage = "Phone Number is required")]
        [Phone(ErrorMessage = "Invalid Phone Number")]
        public string PhoneNumber { get; set; }

        [Display(Name = "Opening Balance")]
        [Required(ErrorMessage = "Opening Balance is required")]
        [Range(0, double.MaxValue, ErrorMessage = "Opening Balance must be a positive value.")]
        public decimal OpeningBalance { get; set; } = 0;

        [Display(Name = "Country")]
        [StringLength(50, ErrorMessage = "Country name can't exceed 50 characters.")]
        public string? Country { get; set; }

        [Display(Name = "City")]
        [StringLength(50, ErrorMessage = "City name can't exceed 50 characters.")]
        public string? City { get; set; }

        [Display(Name = "Address")]
        [Required(ErrorMessage = "Address is required")]
        [StringLength(200, ErrorMessage = "Address can't exceed 200 characters.")]
        public string Address { get; set; }

        [Display(Name = "Bank Name")]
        [StringLength(100, ErrorMessage = "Bank Name can't exceed 100 characters.")]
        public string? BankName { get; set; }

        [Display(Name = "Account Number")]
        [StringLength(50, ErrorMessage = "Account Number can't exceed 50 characters.")]
        public string? AccountNo { get; set; }

        [Display(Name = "Account Name")]
        [StringLength(100, ErrorMessage = "Account Name can't exceed 100 characters.")]
        public string? AccountName { get; set; }

        [Display(Name = "Business Registration Number")]
        [StringLength(50, ErrorMessage = "Business Registration Number can't exceed 50 characters.")]
        public string? BusinessRegistrationNumber { get; set; }

        [Display(Name = "VAT Number")]
        [StringLength(50, ErrorMessage = "VAT Number can't exceed 50 characters.")]
        public string? VatNumber { get; set; }

        [Display(Name = "Tax ID")]
        [StringLength(50, ErrorMessage = "Tax ID can't exceed 50 characters.")]
        public string? TaxId { get; set; }

        [Display(Name = "Business Type")]
        [StringLength(100, ErrorMessage = "Business Type can't exceed 100 characters.")]
        public string? BusinessType { get; set; }  // E.g., Manufacturer, Distributor, Retailer, etc.

        [Display(Name = "Business Start Date")]
        [DataType(DataType.Date)]
        public DateTime? BusinessStartDate { get; set; }

        [Display(Name = "Annual Revenue")]
        [Range(0, double.MaxValue, ErrorMessage = "Annual Revenue must be a positive value.")]
        public decimal? AnnualRevenue { get; set; }

        [Display(Name = "Number of Employees")]
        [Range(0, int.MaxValue, ErrorMessage = "Number of Employees must be a positive value.")]
        public int? NumberOfEmployees { get; set; }

        [Display(Name = "Website URL")]
        [StringLength(200, ErrorMessage = "Website URL can't exceed 200 characters.")]
        [Url(ErrorMessage = "Invalid URL")]
        public string? WebsiteUrl { get; set; }

        [Display(Name = "Added Date/Time")]
        public DateTime AddedDateTime { get; set; } = DateTime.Now;

        [Display(Name = "Last Updated Date/Time")]
        public DateTime? UpdatedDateTime { get; set; }

        [Display(Name = "Status")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Notes")]
        [StringLength(500, ErrorMessage = "Notes can't exceed 500 characters.")]
        public string? Notes { get; set; }

        public ICollection<ProductSupplierPrice> ProductSupplierPrices { get; set; }
    }
}
