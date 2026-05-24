using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.UI.Services;
using POS.Data;
using POS.Models;
using POS.Services;

var builder = WebApplication.CreateBuilder(args);

// 1) Add MVC and Razor Pages
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// 2) Configure the DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3) Configure SMTP & Email (Optional)
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("SmtpSettings")
);
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

// 4) Add ASP.NET Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 5) Add session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 6) Register caching + custom services
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IDefaultSettingService, DefaultSettingService>();
builder.Services.AddScoped<DropdownService>();
builder.Services.AddSingleton<IConfiguration>(builder.Configuration);
builder.Services.AddLogging();

// 7) Configure authentication cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// 8) Register the RolePermissionService so you can inject it
builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();

// 9) Define Authorization Policies for all areas
//    Each policy requires the user to have a claim with type="Permission" and value matching the policy name.
builder.Services.AddAuthorization(options =>
{
    // Dashboard
    options.AddPolicy("CanViewDashboard", policy => policy.RequireClaim("Permission", "CanViewDashboard"));
    // SALES
    options.AddPolicy("CanViewSales", policy => policy.RequireClaim("Permission", "CanViewSales"));
    options.AddPolicy("CanViewPOS", policy => policy.RequireClaim("Permission", "CanViewPOS"));
    options.AddPolicy("CanViewSaleReturn", policy => policy.RequireClaim("Permission", "CanViewSaleReturn"));
    options.AddPolicy("CanViewQuotation", policy => policy.RequireClaim("Permission", "CanViewQuotation"));
    options.AddPolicy("CanViewDeliveryNote", policy => policy.RequireClaim("Permission", "CanViewDeliveryNote"));

    // INVENTORY
    options.AddPolicy("CanViewProducts", policy => policy.RequireClaim("Permission", "CanViewProducts"));
    options.AddPolicy("CanViewCategories", policy => policy.RequireClaim("Permission", "CanViewCategories"));
    options.AddPolicy("CanViewBrands", policy => policy.RequireClaim("Permission", "CanViewBrands"));
    options.AddPolicy("CanViewUnits", policy => policy.RequireClaim("Permission", "CanViewUnits"));
    options.AddPolicy("CanViewBarcode", policy => policy.RequireClaim("Permission", "CanViewBarcode"));

    // PURCHASES
    options.AddPolicy("CanViewPurchases", policy => policy.RequireClaim("Permission", "CanViewPurchases"));
    options.AddPolicy("CanViewPurchaseReturn", policy => policy.RequireClaim("Permission", "CanViewPurchaseReturn"));
    options.AddPolicy("CanViewSupplierPricing", policy => policy.RequireClaim("Permission", "CanViewSupplierPricing"));
    options.AddPolicy("CanViewCostCompare", policy => policy.RequireClaim("Permission", "CanViewCostCompare"));

    // MANAGE STOCK
    options.AddPolicy("CanViewStockAdjustment", policy => policy.RequireClaim("Permission", "CanViewStockAdjustment"));
    options.AddPolicy("CanViewStockTransfer", policy => policy.RequireClaim("Permission", "CanViewStockTransfer"));

    // FINANCE & ACCOUNTS
    options.AddPolicy("CanViewExpenses", policy => policy.RequireClaim("Permission", "CanViewExpenses"));
    options.AddPolicy("CanViewExpCategory", policy => policy.RequireClaim("Permission", "CanViewExpCategory"));

    // PEOPLES
    options.AddPolicy("CanViewCustomers", policy => policy.RequireClaim("Permission", "CanViewCustomers"));
    options.AddPolicy("CanViewSuppliers", policy => policy.RequireClaim("Permission", "CanViewSuppliers"));

    // USERS
    options.AddPolicy("CanViewUsers", policy => policy.RequireClaim("Permission", "CanViewUsers"));
    options.AddPolicy("CanViewRole", policy => policy.RequireClaim("Permission", "CanViewRole"));

    // REPORTS
    // Stock & Inventory
    options.AddPolicy("CanViewStockSummary", policy => policy.RequireClaim("Permission", "CanViewStockSummary"));
    options.AddPolicy("CanViewWarehouseSummary", policy => policy.RequireClaim("Permission", "CanViewWarehouseSummary"));
    options.AddPolicy("CanViewStoreSummary", policy => policy.RequireClaim("Permission", "CanViewStoreSummary"));
    options.AddPolicy("CanViewLowStock", policy => policy.RequireClaim("Permission", "CanViewLowStock"));
    options.AddPolicy("CanViewStockMovement", policy => policy.RequireClaim("Permission", "CanViewStockMovement"));

    // Sales & Customer
    // (some are duplicates of above, like "SaleReturn" - rename if you want separate report permission)
    options.AddPolicy("CanViewSaleReport", policy => policy.RequireClaim("Permission", "CanViewSaleReport"));
    options.AddPolicy("CanViewTopSelling", policy => policy.RequireClaim("Permission", "CanViewTopSelling"));
    options.AddPolicy("CanViewTopSellingCategory", policy => policy.RequireClaim("Permission", "CanViewTopSellingCategory"));
    options.AddPolicy("CanViewTopSellingBrands", policy => policy.RequireClaim("Permission", "CanViewTopSellingBrands"));
    options.AddPolicy("CanViewSaleReturnReport", policy => policy.RequireClaim("Permission", "CanViewSaleReturnReport"));
    options.AddPolicy("CanViewCustomerAccount", policy => policy.RequireClaim("Permission", "CanViewCustomerAccount"));

    // Purchase & Supplier
    options.AddPolicy("CanViewPurchaseReport", policy => policy.RequireClaim("Permission", "CanViewPurchaseReport"));
    options.AddPolicy("CanViewPurchaseReturnReport", policy => policy.RequireClaim("Permission", "CanViewPurchaseReturnReport"));
    options.AddPolicy("CanViewSupplierAccount", policy => policy.RequireClaim("Permission", "CanViewSupplierAccount"));

    // Profit & Financial
    options.AddPolicy("CanViewProfitLoss", policy => policy.RequireClaim("Permission", "CanViewProfitLoss"));
    options.AddPolicy("CanViewExpenseReport", policy => policy.RequireClaim("Permission", "CanViewExpenseReport"));
    options.AddPolicy("CanViewAccountSummary", policy => policy.RequireClaim("Permission", "CanViewAccountSummary"));

    // SETTINGS
    options.AddPolicy("CanViewStore", policy => policy.RequireClaim("Permission", "CanViewStore"));
    options.AddPolicy("CanViewWarehouse", policy => policy.RequireClaim("Permission", "CanViewWarehouse"));
    options.AddPolicy("CanViewCurrency", policy => policy.RequireClaim("Permission", "CanViewCurrency"));
    options.AddPolicy("CanViewBankAccounts", policy => policy.RequireClaim("Permission", "CanViewBankAccounts"));
    options.AddPolicy("CanViewDefaultSetting", policy => policy.RequireClaim("Permission", "CanViewDefaultSetting"));
});

// 10) Add a global authorization filter so all controllers require a signed-in user
builder.Services.AddMvc(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
});

// Now build and configure the app
var app = builder.Build();

// Seed default user and roles
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    await SeedDefaultUserAndRoles(userManager, roleManager);
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Enable session
app.UseSession();

// Enable authentication & authorization
app.UseAuthentication();
app.UseAuthorization();

// Map Razor Pages + Controllers
app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// -------------------------------
// Seed method to create default user and roles
// -------------------------------
async Task SeedDefaultUserAndRoles(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
{
    const string adminRole = "Admin";
    const string adminEmail = "admin@dynsof.com";
    const string adminPassword = "Password@45";

    // Ensure the Admin role exists
    if (!await roleManager.RoleExistsAsync(adminRole))
    {
        await roleManager.CreateAsync(new IdentityRole(adminRole));
    }

    // Check if the admin user exists; if not, create it
    var defaultUser = await userManager.FindByEmailAsync(adminEmail);
    if (defaultUser == null)
    {
        defaultUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            FirstName = "Admin",
            LastName = "User",
            MobileNumber = "1234567890",
            ImageUrl = "~/images/products/default.jpg",
            GuarantorName = "1234567890",
            GuarantorAddress = "1234567890",
            GuarantorIDCARD = "1234567890",
            GuarantorPhoneNumber = "1234567890"
        };

        var result = await userManager.CreateAsync(defaultUser, adminPassword);
        if (result.Succeeded)
        {
            var addToRoleResult = await userManager.AddToRoleAsync(defaultUser, adminRole);
            if (!addToRoleResult.Succeeded)
            {
                Console.WriteLine("Error adding Admin user to role: " +
                    string.Join(", ", addToRoleResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            Console.WriteLine("Error creating Admin user: " +
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
