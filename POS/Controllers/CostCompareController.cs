using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;

namespace POS.Controllers
{
    public class CostCompareController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const int PageSize = 25;

        public CostCompareController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Main page
        public IActionResult Index()
            => View();

        // 2. Select2 lookup for Products
        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string searchTerm = "", int page = 1)
        {
            var query = _context.Products
                                .Where(p =>
                                    p.Name.Contains(searchTerm) ||
                                    p.Code.Contains(searchTerm));

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(p => new
                {
                    id = p.ProductId,
                    text = $"{p.Name} ({p.Code})"
                })
                .ToListAsync();

            return Json(new
            {
                items,
                hasMore = (page * PageSize) < totalCount
            });
        }

        // 3. JSON for cost comparison, loading from ProductSupplierPrice
        [HttpGet]
        public async Task<IActionResult> GetCostComparison(int productId, string priceOrder = "asc")
        {
            if (productId == 0)
                return BadRequest("Product ID is required.");

            var query = _context
                .Set<ProductSupplierPrice>()
                .AsNoTracking()
                .Include(p => p.Supplier)
                .Where(p => p.ProductId == productId)
                .Select(p => new CostComparisonDto
                {
                    Supplier = p.Supplier.Name,
                    Cost = p.Cost,
                    Currency = p.Currency,
                    MinimumOrderQuantity = p.MinimumOrderQuantity,
                    LastUpdated = p.LastUpdated
                });

            query = priceOrder.Equals("desc", StringComparison.OrdinalIgnoreCase)
                  ? query.OrderByDescending(x => x.Cost)
                  : query.OrderBy(x => x.Cost);

            var results = await query.ToListAsync();
            return Json(results);
        }
    }
}
