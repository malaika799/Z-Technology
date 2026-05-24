using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    public class ProductSupplierPricesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private const int PageSize = 25;   // Select2 page size

        public ProductSupplierPricesController(ApplicationDbContext db) => _db = db;

        /* ───────────────────────── INDEX ───────────────────────── */
        public IActionResult Index() => View();

        /* ───────────────────────── UPSERT (GET) ───────────────────────── */
        public async Task<IActionResult> Upsert(int? id)
        {
            if (id is null) return View(new ProductSupplierPrice());

            var entity = await _db.ProductSupplierPrices
                                  .Include(p => p.Product)
                                  .Include(p => p.Supplier)
                                  .FirstOrDefaultAsync(p => p.Id == id);

            if (entity is null) return NotFound();

            // Pass default selections to the View (Select2 will pre-populate)
            ViewData["SelectedProduct"] = new { id = entity.ProductId, text = entity.Product.Name };
            ViewData["SelectedSupplier"] = new { id = entity.SupplierId, text = entity.Supplier.Name };

            return View(entity);
        }

        /* ───────────────────────── UPSERT (POST) ───────────────────────── */
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(ProductSupplierPrice vm)
        {
            // Duplicate protection
            bool duplicate = await _db.ProductSupplierPrices
                .AnyAsync(p => p.ProductId == vm.ProductId &&
                               p.SupplierId == vm.SupplierId &&
                               p.Id != vm.Id);

            if (duplicate)
                ModelState.AddModelError(string.Empty, "This supplier already has a price for this product.");

            ModelState.Remove("Supplier");
            ModelState.Remove("Product");

            if (!ModelState.IsValid)
            {
                // keep dropdown selections on validation failure
                ViewData["SelectedProduct"] = await _db.Products
                    .Where(x => x.ProductId == vm.ProductId)
                    .Select(x => new { id = x.ProductId, text = x.Name })
                    .FirstOrDefaultAsync();

                ViewData["SelectedSupplier"] = await _db.Supplier
                    .Where(x => x.Id == vm.SupplierId)
                    .Select(x => new { id = x.Id, text = x.Name })
                    .FirstOrDefaultAsync();

                return View(vm);
            }

            if (vm.Id == 0)
            {
                vm.LastUpdated = DateTime.Now;
                _db.ProductSupplierPrices.Add(vm);
                TempData["success"] = "Price created successfully!";
            }
            else
            {
                var dbRec = await _db.ProductSupplierPrices.FindAsync(vm.Id);
                if (dbRec is null) return NotFound();

                dbRec.ProductId = vm.ProductId;
                dbRec.SupplierId = vm.SupplierId;
                dbRec.Cost = vm.Cost;
                dbRec.Currency = vm.Currency;
                dbRec.MinimumOrderQuantity = vm.MinimumOrderQuantity;
                dbRec.LastUpdated = DateTime.Now;

                _db.ProductSupplierPrices.Update(dbRec);
                TempData["success"] = "Price updated successfully!";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        /* ───────────────────────── DELETE ───────────────────────── */
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var record = await _db.ProductSupplierPrices.FindAsync(id);
            if (record is null)
                return Json(new { success = false, message = "Record not found." });

            _db.ProductSupplierPrices.Remove(record);
            await _db.SaveChangesAsync();
            return Json(new { success = true });
        }

        // POST: Load list for DataTables
        [HttpPost]
        public async Task<IActionResult> GetPriceList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            var start = Convert.ToInt32(Request.Form["start"].FirstOrDefault());
            var length = Convert.ToInt32(Request.Form["length"].FirstOrDefault());
            var searchTerm = Request.Form["search[value]"].FirstOrDefault()?.Trim();

            // Base query for total count
            var baseQuery = _db.ProductSupplierPrices
                .Include(p => p.Product)
                .Include(p => p.Supplier)
                .AsNoTracking();

            var totalRecords = await baseQuery.CountAsync();

            // Apply search filter
            var filteredQuery = string.IsNullOrEmpty(searchTerm)
                ? baseQuery
                : baseQuery.Where(p =>
                    p.Product.Name.Contains(searchTerm) ||
                    p.Supplier.Name.Contains(searchTerm) ||
                    p.Currency.Contains(searchTerm));

            var filteredRecords = await filteredQuery.CountAsync();

            // Page and shape data
            var data = await filteredQuery
                .OrderByDescending(p => p.Id)
                .Skip(start)
                .Take(length)
                .Select(p => new
                {
                    p.Id,
                    product = p.Product.Name,
                    supplier = p.Supplier.Name,
                    cost = p.Cost.ToString("N2"),
                    currency = p.Currency,
                    moq = p.MinimumOrderQuantity,
                    lastUpdated = p.LastUpdated
                })
                .ToListAsync();

            return Json(new
            {
                draw,
                recordsTotal = totalRecords,
                recordsFiltered = filteredRecords,
                data
            });
        }

        /* ───────────────────────── SELECT2 – COMBINED ENDPOINT ───────────────────────── */
        [HttpGet]
        public async Task<IActionResult> GetDropdownData(string entityType, string searchTerm, int page = 1)
        {
            var skip = (page - 1) * PageSize;
            object? results = entityType.ToLower() switch
            {
                "product" => await _db.Products
                    .Where(p => string.IsNullOrEmpty(searchTerm) || p.Name.Contains(searchTerm))
                    .OrderBy(p => p.Name)
                    .Skip(skip).Take(PageSize)
                    .Select(p => new { id = p.ProductId, text = p.Name })
                    .ToListAsync(),

                "supplier" => await _db.Supplier
                    .Where(s => string.IsNullOrEmpty(searchTerm) || s.Name.Contains(searchTerm))
                    .OrderBy(s => s.Name)
                    .Skip(skip).Take(PageSize)
                    .Select(s => new { id = s.Id, text = s.Name })
                    .ToListAsync(),

                _ => null
            };

            return Json(new
            {
                items = results,
                hasMore = (results as System.Collections.ICollection)?.Count == PageSize
            });
        }

        /* ───────────────────────── GetItemById  (pre-select on edit) ───────────────────────── */
        [HttpGet]
        public async Task<IActionResult> GetItemById(int id, string entityType)
        {
            object? item = entityType.ToLower() switch
            {
                "product" => await _db.Products
                    .Where(x => x.ProductId == id)
                    .Select(x => new { id = x.ProductId, text = x.Name })
                    .FirstOrDefaultAsync(),

                "supplier" => await _db.Supplier
                    .Where(x => x.Id == id)
                    .Select(x => new { id = x.Id, text = x.Name })
                    .FirstOrDefaultAsync(),

                _ => null
            };

            return Json(item);
        }
    }
}
