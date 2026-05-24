using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Processing;

namespace POS.Controllers
{
    public class DefaultSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDefaultSettingService _defaultSettingService;
        private readonly string _imgRoot;

        public DefaultSettingsController(
            ApplicationDbContext context,
            IDefaultSettingService defaultSettingService)
        {
            _context = context;
            _defaultSettingService = defaultSettingService;
            _imgRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
        }

        /* -------------------------------------------------  GET  */
        public async Task<IActionResult> Index()
        {
            var def = await _context.DefaultSettings
                                    .Include(d => d.Customer)
                                    .Include(d => d.Currency)
                                    .FirstOrDefaultAsync();

            if (def == null) return NotFound("Default settings not found.");

            ViewBag.Currencies = await _context.Currency.ToListAsync();
            ViewData["DefaultCustomerID"] = def.CustomerId;
            ViewData["DefaultCustomerName"] = def.Customer?.Name ?? "Default Customer";
            ViewData["DefaultCurrencyID"] = def.CurrencyId;
            ViewData["DefaultCurrencyName"] =
                $"{def.Currency?.Name} ({def.Currency?.Symbol})";

            return View(def);
        }

        /* -------------------------------------------------  POST  */
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            DefaultSetting vm,
            IFormFile? ProductImage)
        {
            ModelState.Remove("Currency");
            ModelState.Remove("Customer");

            if (!_context.Currency.Any(c => c.Id == vm.CurrencyId))
                ModelState.AddModelError("CurrencyId", "Invalid currency selected.");

            if (!_context.Customer.Any(c => c.Id == vm.CustomerId))
                ModelState.AddModelError("CustomerId", "Invalid customer selected.");

            if (!ModelState.IsValid)
                return View("Index", vm);      // redisplay with validation errors

            var entity = await _context.DefaultSettings.FirstOrDefaultAsync();
            if (entity == null) return NotFound();

            /* =====  IMAGE HANDLING  ===== */
            if (ProductImage != null && ProductImage.Length > 0)
            {
                if (ProductImage.Length > 1_048_576)   // 1 MB
                {
                    ModelState.AddModelError("LogoPath", "File size exceeds 1 MB.");
                    return View("Index", vm);
                }

                // remove old file (if any)
                if (!string.IsNullOrWhiteSpace(entity.LogoPath))
                {
                    var oldAbs = Path.Combine(_imgRoot,
                                              Path.GetFileName(entity.LogoPath));
                    if (System.IO.File.Exists(oldAbs)) System.IO.File.Delete(oldAbs);
                }

                entity.LogoPath = await ProcessAndSaveImageAsync(ProductImage);
            }
            else
            {
                // keep existing logo if no new file supplied
                entity.LogoPath = vm.LogoPath ?? Request.Form["ExistingLogoPath"];
            }

            /* =====  COPY OTHER FIELDS  ===== */
            UpdateEntity(entity, vm);
            _context.Update(entity);
            await _context.SaveChangesAsync();
            await _defaultSettingService.RefreshDefaultSettingCacheAsync();

            TempData["success"] = "Default setting updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        /* ----------------  HELPER: resize & save while keeping transparency  */
        private async Task<string> ProcessAndSaveImageAsync(IFormFile file)
        {
            var validExt = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!validExt.Contains(ext))
                throw new InvalidOperationException("Unsupported image format.");

            if (!Directory.Exists(_imgRoot)) Directory.CreateDirectory(_imgRoot);

            var uniqueName = $"{Guid.NewGuid()}{ext}";
            var destPath = Path.Combine(_imgRoot, uniqueName);

            using var img = await Image.LoadAsync(file.OpenReadStream());

            // resize but keep aspect ratio – max 500 × 500
            img.Mutate(x => x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(500, 500)
            }));

            // Save in the same (or best) format to preserve transparency
            IImageEncoder encoder = ext switch
            {
                ".png" => new SixLabors.ImageSharp.Formats.Png.PngEncoder(),
                ".gif" => new SixLabors.ImageSharp.Formats.Gif.GifEncoder(),
                ".webp" => new SixLabors.ImageSharp.Formats.Webp.WebpEncoder(),
                _ => new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder() // opaque
            };
            await img.SaveAsync(destPath, encoder);

            // return relative web-path, e.g. /images/products/xyz.png
            return $"/images/products/{uniqueName}";
        }

        /* ----------------  HELPER: copy scalar props  */
        private static void UpdateEntity(DefaultSetting e, DefaultSetting v)
        {
            e.CurrencyId = v.CurrencyId;
            e.IsCurrencyIconRightSide = v.IsCurrencyIconRightSide;
            e.CompanyName = v.CompanyName;
            e.DefaultEmail = v.DefaultEmail;
            e.CompanyPhone = v.CompanyPhone;
            e.Footer = v.Footer;
            e.DevelopedBy = v.DevelopedBy;
            e.CustomerId = v.CustomerId;
            e.Country = v.Country;
            e.State = v.State;
            e.City = v.City;
            e.PostalCode = v.PostalCode;
            e.Address = v.Address;
            e.DateFormat = v.DateFormat;
            e.UpdatedDateTime = DateTime.UtcNow;
        }

        /* -------------------------------------------------  API: currencies  */
        [HttpGet("api/currency")]
        public IActionResult GetCurrencies(string q = "", int page = 1, int pageSize = 10)
        {
            var query = _context.Currency.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(c => c.Name.Contains(q));

            var items = query.OrderBy(c => c.Name)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize)
                             .Select(c => new { id = c.Id, name = c.Name, symbol = c.Symbol })
                             .ToList();

            return Ok(new
            {
                items,
                hasMore = items.Count == pageSize
            });
        }
    }
}
