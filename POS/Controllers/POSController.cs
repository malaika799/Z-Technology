using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    public class POSController : Controller
    {
        private readonly ApplicationDbContext _context;

        public POSController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> SearchProducts(string term, int storeId)
        {
            if (string.IsNullOrWhiteSpace(term) || storeId <= 0)
                return Json(new List<object>()); // Return an empty list if term or storeId is invalid

            // Query the database for matching products within the selected store
            var results = await _context.Products
                .Where(p => (p.Name.Contains(term) || p.Code.Contains(term)) // Perform a case-insensitive search
                             && _context.Stocks.Any(s => s.ProductId == p.ProductId && s.StoreId == storeId && s.Quantity > 0)) // Filter by store and stock > 0
                .OrderBy(p => p.Name) // Sort results alphabetically
                .Take(15)             // Limit the number of results
                .Select(p => new
                {
                    id = p.ProductId,
                    label = p.Name,
                    code = p.Code,
                })
                .ToListAsync();

            return Json(results);
        }


        [HttpGet]
        public async Task<IActionResult> SearchProductByBarcode(string barcode, int storeId)
        {
            if (string.IsNullOrEmpty(barcode))
            {
                return BadRequest(new { error = "Barcode cannot be empty" });
            }

            if (storeId <= 0)
            {
                return BadRequest(new { error = "Store ID is invalid" });
            }

            // Query the database for the product within the selected store
            var product = await _context.Products
                .Where(p => p.Code.Contains(barcode) &&
                            _context.Stocks.Any(s => s.ProductId == p.ProductId && s.StoreId == storeId && s.Quantity > 0)) // Filter by store and stock > 0
                .Select(p => new
                {
                    id = p.ProductId,
                    label = p.Name,
                    code = p.Code,
                })
                .ToListAsync();

            if (product != null && product.Any())
            {
                return Json(product); // Return the product if found
            }

            return NotFound(new { error = "Product not found in the selected store" });
        }

        public IActionResult Index()
        {
            HttpContext.Session.Remove("CartItems");

            // Prepare the view model
            var model = new POSViewModel
            {
                Categories = _context.Category.Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.CategoryName
                }).ToList(),
            };

            return View(model); // Pass the populated view model to the view
        }

        [HttpGet]
        [Route("api/customers")]
        public IActionResult GetCustomers(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<Customer> query = _context.Customer;

            if (top && string.IsNullOrEmpty(q))
            {
                query = query.Where(c => c.Name.Contains(q))
                             .OrderByDescending(c => c.AddedDateTime)
                             .Take(5);
            }
            else
            {
                // Standard search with pagination
                query = query.Where(c => c.Name.Contains(q))
                             .OrderBy(c => c.Name)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var customers = query
                .Select(c => new
                {
                    Id = c.Id,
                    name = $"{c.Name} ({c.PhoneNumber})"
                })
                .ToList();


            return Ok(new
            {
                items = customers,
                hasMore = !top && customers.Count == pageSize
            });
        }

        [HttpGet]
        [Route("api/stores")]
        public IActionResult GetStores(string q = "", bool top = false, int page = 1, int pageSize = 10)
        {
            IQueryable<Store> query = _context.Store;

            if (top && string.IsNullOrEmpty(q))
            {
                query = query.Where(c => c.StoreName.Contains(q))
                             .OrderByDescending(c => c.AddedDateTime)
                             .Take(5);
            }
            else
            {
                // Standard search with pagination
                query = query.Where(c => c.StoreName.Contains(q))
                             .OrderBy(c => c.StoreName)
                             .Skip((page - 1) * pageSize)
                             .Take(pageSize);
            }

            var stores = query
                .Select(c => new { id = c.Id, name = c.StoreName })
                .ToList();

            return Ok(new
            {
                items = stores,
                hasMore = !top && stores.Count == pageSize
            });
        }

        [HttpGet]
        [Route("api/products")]
        public IActionResult GetProducts(int storeId, int categoryId = 0, int page = 1, int pageSize = 50)
        {
            // Base query to fetch products
            var query = _context.Products.AsQueryable();

            // Filter by storeId
            if (storeId > 0)
            {
                query = query.Where(p => _context.Stocks
                    .Where(s => s.StoreId == storeId)
                    .Select(s => s.ProductId)
                    .Contains(p.ProductId));
            }

            // Filter by categoryId (if provided)
            if (categoryId > 0)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            // Retrieve the products
            var products = query
                .Select(p => new
                {
                    id = p.ProductId,
                    name = p.Name,
                    code = p.Code,
                    imageUrl = p.ImageUrl,
                    cost = p.ProductCost,
                    price = p.ProductPrice,
                    unit = p.Unit.UnitName,
                    stock = _context.Stocks
                        .Where(s => s.ProductId == p.ProductId && s.StoreId == storeId)
                        .Sum(s => (decimal?)s.Quantity) ?? 0
                })
                //.Where(p => p.stock > 0) // Only include products with stock > 0
                .OrderBy(p => p.name) // Sort products alphabetically
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Return products and pagination information
            return Ok(new
            {
                items = products,
                hasMore = products.Count == pageSize // Indicates if more products are available
            });
        }

        [HttpPost]
        public IActionResult SetSelectedStore(int storeId)
        {
            // Store the selected store ID in session
            HttpContext.Session.SetInt32("SelectedStoreId", storeId);

            return Json(new { success = true });
        }



        [HttpPost]
        public IActionResult AddToCart(int productId)
        {
            // 1) Determine which store is selected
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected. Please select a store first." });
            }

            // 2) Fetch the product and ensure it exists
            var product = _context.Products.Find(productId);
            if (product == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Product not found." });
            }

            // 3) Check current stock in that store
            var totalStock = _context.Stocks
                .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
                .Sum(s => (decimal?)s.Quantity) ?? 0m;

            // If there's no record OR zero stock, user can't add
            if (totalStock <= 0)
            {
                return Json(new { success = false, stockError = true, errorMessage = "This item is out of stock in the selected store." });
            }

            // 4) Get the current cart from session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();

            // 5) Check if this product is already in the cart
            var existingItem = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (existingItem != null)
            {
                // The new quantity if we add 1 more
                var newQuantity = existingItem.Quantity + 1;

                // Compare to the stock
                if (newQuantity > totalStock)
                {
                    return Json(new
                    {
                        success = false,
                        stockError = true,
                        errorMessage = $"Not enough stock. Available: {totalStock}."
                    });
                }

                // It's safe: update cart
                existingItem.Quantity = newQuantity;
                existingItem.SubTotal = existingItem.Quantity * existingItem.Price;
            }
            else
            {
                // For a brand-new entry, we add quantity=1
                if (1 > totalStock)
                {
                    // This means stock is 0 or negative
                    return Json(new
                    {
                        success = false,
                        stockError = true,
                        errorMessage = $"No stock available for {product.Name}."
                    });
                }

                cartItems.Add(new CartItemViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    SerialNumber = "",
                    Code = product.Code,
                    Quantity = 1,
                    Price = product.ProductPrice,
                    Cost = product.ProductCost,
                    Discount = 0,
                    Tax = 0,
                    SubTotal = product.ProductPrice
                });
            }

            // 6) Save updated cart to session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // 7) Return success
            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int productId, decimal change)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected." });
            }

            // 2) Get the cart items from session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();

            // 3) Find the cart item
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (item == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Cart item not found." });
            }

            // 4) Compute new quantity
            decimal newQuantity = item.Quantity + change;

            // If they drop below 1, block or remove item
            if (newQuantity < 1)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = "Quantity cannot be less than 1."
                });
            }

            // 5) Check if enough stock in DB
            
            var totalStock = _context.Stocks
                .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
                .Sum(s => (decimal?)s.Quantity) ?? 0m;

            if (newQuantity > totalStock)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = $"Insufficient stock. Available: {totalStock}."
                });
            }

            // 6) Update in cart
            item.Quantity = newQuantity;
            item.SubTotal = item.Quantity * item.Price;

            // 7) Save session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }

        [HttpPost]
        public IActionResult UpdateQuantityDirectly(int productId, decimal quantity)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected." });
            }

            // 2) Validate the requested quantity
            if (quantity < 1)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = "Quantity cannot be less than 1."
                });
            }

            // 3) Get cart
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);
            if (item == null)
            {
                return Json(new { success = false, stockError = true, errorMessage = "Cart item not found." });
            }

            // 4) Check the store's stock
            var totalStock = _context.Stocks
                .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
                .Sum(s => (decimal?)s.Quantity) ?? 0m;

            if (totalStock < quantity)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = $"Insufficient stock. Available: {totalStock}."
                });
            }

            // 5) Update the cart item
            item.Quantity = quantity;
            item.SubTotal = item.Quantity * item.Price;

            // If they typed 0 or negative, you could remove it instead, but we already blocked that above.

            // 6) Save session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // 7) Return success
            return Json(new
            {
                success = true,
                cartItems,
                total = cartItems.Sum(ci => ci.SubTotal)
            });
        }


        [HttpPost]
        public IActionResult UpdateCartItem(int productId, decimal quantity, decimal price, decimal discount, decimal tax, string serialNumber)
        {
            // 1) Which store is selected?
            int? storeId = HttpContext.Session.GetInt32("SelectedStoreId");
            if (storeId == null)
            {
                storeId = 1;
                //return Json(new { success = false, stockError = true, errorMessage = "No store selected." });
            }

            // 3) Check current stock in that store
            var totalStock = _context.Stocks
                .Where(s => s.ProductId == productId && s.StoreId == storeId.Value)
                .Sum(s => (decimal?)s.Quantity) ?? 0m;

            if (quantity > totalStock)
            {
                return Json(new
                {
                    success = false,
                    stockError = true,
                    errorMessage = "Quantity cannot exceed available stock."
                });
            }



            // Retrieve the cart items from the session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (item != null)
            {
                // Update all fields for the cart item
                item.Quantity = quantity;
                item.Price = price;
                item.Discount = discount; // Assuming CartItemViewModel has a Discount field
                item.Tax = tax; // Assuming CartItemViewModel has a Tax field
                item.SerialNumber = serialNumber; // Update the serial number

                if (item.Quantity <= 0)
                {
                    // Remove item if quantity is zero or less
                    cartItems.Remove(item);
                }
                else
                {
                    // Recalculate the subtotal
                    var taxableAmount = item.Quantity * item.Price;
                    item.SubTotal = (taxableAmount - item.Discount) + (item.Tax / 100) * taxableAmount;
                }
            }

            // Save the updated cart items back to the session
            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);

            // Return the updated cart as JSON
            return Json(new { success = true, cartItems, total = cartItems.Sum(ci => ci.SubTotal) });
        }

        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            var item = cartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (item != null)
            {
                cartItems.Remove(item);
            }

            HttpContext.Session.SetObjectAsJson("CartItems", cartItems);
            return Json(new { success = true, cartItems, total = cartItems.Sum(ci => ci.SubTotal) });
        }

        [HttpPost]
        [Route("POS/HoldInvoice")] // Matches '/POS/HoldInvoice'
        public IActionResult HoldInvoice(StoreDetailsViewModel storeDetails, CustomerDetailsViewModel customerDetails)
        {
            // Retrieve the current cart from the session
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems") ?? new List<CartItemViewModel>();
            if (!cartItems.Any())
            {
                return Json(new { success = false, message = "No items in the cart to hold." });
            }

            // Retrieve or initialize held invoices
            var heldInvoices = HttpContext.Session.GetObjectFromJson<List<HeldInvoiceViewModel>>("HeldInvoices") ?? new List<HeldInvoiceViewModel>();

            // Add the current cart, store details, and customer details as a new held invoice
            heldInvoices.Add(new HeldInvoiceViewModel
            {
                CartItems = cartItems,
                StoreDetails = storeDetails,
                CustomerDetails = customerDetails, // Include customer details
            });

            // Save back to the session
            HttpContext.Session.SetObjectAsJson("HeldInvoices", heldInvoices);

            // Clear the current cart after holding the invoice
            HttpContext.Session.Remove("CartItems");

            return Json(new { success = true, holdCount = heldInvoices.Count });
        }

        [HttpGet]
        public IActionResult GetHeldInvoices()
        {
            var heldInvoices = HttpContext.Session.GetObjectFromJson<List<HeldInvoiceViewModel>>("HeldInvoices") ?? new List<HeldInvoiceViewModel>();
            return Json(new { success = true, heldInvoices });
        }

        [HttpGet]
        [Route("POS/GetHeldInvoice/{id}")]
        public IActionResult GetHeldInvoice(int id)
        {
            // Retrieve held invoices from the session
            var heldInvoices = HttpContext.Session.GetObjectFromJson<List<HeldInvoiceViewModel>>("HeldInvoices") ?? new List<HeldInvoiceViewModel>();

            // Validate the invoice ID
            if (id < 0 || id >= heldInvoices.Count)
                return Json(new { success = false, message = "Invalid invoice ID." });

            // Get the selected invoice
            var invoice = heldInvoices[id];

            // Restore the cart items to the current session
            HttpContext.Session.SetObjectAsJson("CartItems", invoice.CartItems);

            // Restore the selected store and customer details to session or client
            var storeDetails = invoice.StoreDetails;
            var customerDetails = invoice.CustomerDetails;

            // Remove the held invoice from the list
            heldInvoices.RemoveAt(id);
            HttpContext.Session.SetObjectAsJson("HeldInvoices", heldInvoices);

            // Calculate the total for the restored cart
            var total = invoice.CartItems.Sum(ci => ci.SubTotal);

            // Return the restored invoice details
            return Json(new
            {
                success = true,
                invoice,
                storeDetails,
                customerDetails,
                holdCount = heldInvoices.Count,
                total
            });
        }

        [HttpPost]
        public IActionResult CompleteSale(SaleViewModel saleDetails)
        {
            var cartItems = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("CartItems");
            if (cartItems == null || !cartItems.Any())
            {
                return Json(new { success = false, message = "No items in the cart to process." });
            }

            if (saleDetails.CustomerId <= 0)
            {
                return Json(new { success = false, message = "Please select a valid customer." });
            }

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                var sale = new Sale
                {
                    SaleDate = DateTime.Now,
                    CustomerId = saleDetails.CustomerId,
                    StoreId = saleDetails.StoreId,
                    OrderTax = saleDetails.OrderTax,
                    Discount = saleDetails.Discount,
                    TotalCost = saleDetails.TotalCost,
                    PaidAmount = saleDetails.PaidAmount,
                    Balance = saleDetails.Balance,
                    Status = "Completed",
                    PaymentStatus = "Paid",
                    PaymentType = saleDetails.PaymentType,
                    AddedDateTime = DateTime.Now
                };

                _context.Sales.Add(sale);
                _context.SaveChanges();

                foreach (var item in cartItems)
                {
                    var saleDetail = new SaleDetail
                    {
                        SaleId = sale.Id,
                        ProductId = item.ProductId,
                        SerialNo = item.SerialNumber,
                        NetUnitPrice = item.Price,
                        Quantity = item.Quantity,
                        Discount = item.Discount,
                        Tax = item.Tax,
                        Subtotal = item.SubTotal
                    };

                    CreateStockHistory(sale.Id, item.ProductId, saleDetails.StoreId, item.Quantity);
                    _context.SaleDetails.Add(saleDetail);
                }

                _context.SaveChanges();
                CreatePaymentTransaction(sale);

                HttpContext.Session.Remove("CartItems");
                transaction.Commit();

                return Json(new { success = true, cartItems, sale.Id });
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return Json(new { success = false, message = "An error occurred: " + ex.Message });
            }
        }

        private void CreateStockHistory(int saleId, int productId, int storeId, decimal quantity)
        {
            var stockHistory = new Stock
            {
                ReferenceNo = $"SO-{saleId}",
                ProductId = productId,
                StoreId = storeId,
                Quantity = -quantity, // Negative because it's a sale
                StockType = "Sale",
                TransactionDate = DateTime.Now,
                Remarks = $"Sale #{saleId}",
                AddedDateTime = DateTime.Now
            };

            _context.Stocks.Add(stockHistory);
            _context.SaveChanges();
        }

        private void CreatePaymentTransaction(Sale sale)
        {
            var paymentTransaction = new CustomerAccount
            {
                CustomerId = sale.CustomerId,
                ReferenceNo = $"SO-{sale.Id}",
                TransactionType = "Credit", // Payment decreases the customer's balance
                Amount = sale.PaidAmount,
                TransactionDate = DateTime.Now,
                PaymentType = sale.PaymentType,
                Remarks = $"Payment for Sale #{sale.Id}"
            };

            _context.CustomerAccounts.Add(paymentTransaction);
            _context.SaveChanges();
        }

        [HttpGet]
        [Route("api/recent-sales")]
        public IActionResult GetRecentSales()
        {
            // Fetch the most recent 5 sales, ordered by SaleDate descending
            var recentSales = _context.Sales
                .Include(s => s.Customer) // Include customer details
                .Include(s => s.Store)    // Include store details
                .OrderByDescending(s => s.SaleDate)
                .Take(10)
                .Select(s => new
                {
                    Id = s.Id,
                    SaleDate = s.SaleDate.ToString("yyyy-MM-dd"),
                    CustomerName = s.Customer.Name + " (" + s.Customer.PhoneNumber + ")",
                    StoreName = s.Store.StoreName,
                    TotalCost = s.TotalCost,
                    Status = s.Status,
                    PaymentStatus = s.PaymentStatus
                })
                .ToList();

            return Json(new { success = true, sales = recentSales });
        }

        public IActionResult Print(int id)
        {
            // Fetch the sale and its details
            var sale = _context.Sales
                .Include(s => s.SaleDetails)
                .ThenInclude(sd => sd.Product)
                .Include(s => s.Customer)
                .Include(s => s.Store)
                .FirstOrDefault(s => s.Id == id);

            if (sale == null)
            {
                return NotFound("Sale not found.");
            }

            // Handle potential null references in related entities
            var customerName = sale.Customer?.Name ?? "Unknown Customer";
            var customerPhone = sale.Customer?.PhoneNumber ?? "N/A";
            var storeName = sale.Store?.StoreName ?? "Unknown Store";

            // Map sale details to the ViewModel
            var viewModel = new ThermalInvoiceViewModel
            {
                SaleID = sale.Id,
                CustomerName = $"{customerName} ({customerPhone})",
                StoreName = storeName,
                SaleDate = sale.SaleDate,
                CartItems = sale.SaleDetails.Select(sd => new CartItemViewModel
                {
                    ProductId = sd.ProductId,
                    ProductName = sd.Product?.Name ?? "Unknown Product",
                    SerialNumber = sd.SerialNo ?? "N/A",
                    Code = sd.Product?.Code ?? "N/A",
                    Quantity = sd.Quantity,
                    Price = sd.NetUnitPrice,
                    Discount = sd.Discount,
                    Tax = sd.Tax,
                    SubTotal = sd.Quantity * sd.NetUnitPrice
                }).ToList(),
                Subtotal = sale.TotalCost - sale.OrderTax - sale.Discount,
                Tax = sale.OrderTax,
                Discount = sale.Discount,
                Total = sale.TotalCost
            };

            return View(viewModel);
        }


        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Fetch the sale order
                var saleOrder = await _context.Sales
                    .Include(so => so.SaleDetails)
                    .FirstOrDefaultAsync(so => so.Id == id);

                if (saleOrder == null)
                {
                    return Json(new { success = false, message = "Sale order not found." });
                }

                // Remove related stock transactions based on the reference number
                var referenceNo = $"SO-{id}";
                var stocksToRemove = await _context.Stocks
                    .Where(s => s.ReferenceNo == referenceNo && s.StoreId == saleOrder.StoreId)
                    .ToListAsync();

                if (stocksToRemove.Any())
                {
                    _context.Stocks.RemoveRange(stocksToRemove);
                }
                else
                {
                    Console.WriteLine($"No stocks found for ReferenceNo: {referenceNo} and StoreId: {saleOrder.StoreId}");
                }

                // Remove any additional transactions or records related to this order
                var orderTransactions = await _context.CustomerAccounts
                    .Where(t => t.ReferenceNo.Contains($"SO-{id}"))
                    .ToListAsync();

                if (orderTransactions.Any())
                {
                    _context.CustomerAccounts.RemoveRange(orderTransactions);
                }

                // Finally, remove the sale order itself
                _context.Sales.Remove(saleOrder);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Sale order and all related transactions deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }

    }
}
