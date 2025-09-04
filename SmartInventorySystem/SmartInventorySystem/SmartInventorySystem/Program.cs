using Microsoft.EntityFrameworkCore;
using Serilog;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using SmartInventorySystem.Data;
using SmartInventorySystem.Models;
using SmartInventorySystem.Services;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.SignIn.RequireConfirmedAccount = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();


builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();


builder.Services.AddTransient<IEmailSender, EmailSender>();


builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
});

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(Log.Logger);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Welcome}/{id?}"
);

app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await EnsureRolesAsync(services);
        await CreateDefaultAdminAsync(services);
        await CreateTestUserAsync(
            services,
            "testcustomer@example.com",
            "Customer@123",
            "Test",
            "Customer",
            "Customer"
        );
        await CreateTestUserAsync(
            services,
            "testseller@example.com",
            "Seller@123",
            "Test",
            "Seller",
            "Seller"
        );
      
        await CreateSampleOrderAsync(services);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error during initialization: {ex}");
    }
}

app.Run();

static async Task EnsureRolesAsync(IServiceProvider serviceProvider)
{
    var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var roles = new[] { "Admin", "Customer", "Seller" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}

static async Task CreateDefaultAdminAsync(IServiceProvider serviceProvider)
{
    var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var adminEmail = "admin@gmail.com";
    var adminPassword = "Admin@123";
    var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
    if (existingAdmin == null)
    {
        var adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FirstName = "Super",
            LastName = "Admin",
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
        else
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"Failed to create admin user: {error.Description}");
            }
        }
    }
}

static async Task CreateTestUserAsync(
    IServiceProvider serviceProvider,
    string email,
    string password,
    string firstName,
    string lastName,
    string role)
{
    var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    
    var existingUser = await userManager.FindByEmailAsync(email);
    if (existingUser == null)
    {
        var newUser = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            EmailConfirmed = true
        };
        var createResult = await userManager.CreateAsync(newUser, password);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(newUser, role);
            Console.WriteLine($"Created {role} user '{email}' successfully.");
        }
        else
        {
            foreach (var error in createResult.Errors)
            {
                Console.WriteLine($"Error creating {role} user: {error.Description}");
            }
        }
    }
    else
    {
        Console.WriteLine($"{role} user '{email}' already exists. Skipping creation.");
    }
}

static async Task CreateSampleOrderAsync(IServiceProvider serviceProvider)
{
    var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
    
    if (!await context.Orders.AnyAsync())
    {
     
        var laptop = await context.Products.FirstOrDefaultAsync(p => p.Name == "Laptop");
        var headphones = await context.Products.FirstOrDefaultAsync(p => p.Name == "Headphones");
        var smartphone = await context.Products.FirstOrDefaultAsync(p => p.Name == "Smartphone");

        if (laptop != null && headphones != null && smartphone != null)
        {
       
            var torontoTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, 
                TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"));

            var order = new Order
            {
                OrderNumber = Guid.NewGuid().ToString().Substring(0, 8).ToUpper(),
                CustomerName = "Sample Customer",
                CustomerEmail = "sample.customer@example.com",
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Processing,
                History = $"[{torontoTime:yyyy-MM-dd HH:mm:ss}] Order created\n" +
                         $"[{torontoTime:yyyy-MM-dd HH:mm:ss}] Status set to {OrderStatus.Processing}"
            };

            context.Orders.Add(order);
            await context.SaveChangesAsync();

         
            var orderItems = new List<OrderItem>
            {
                new OrderItem {
                    OrderId = order.Id,
                    ProductId = laptop.Id,
                    Quantity = 1,
                    Price = laptop.Price
                },
                new OrderItem {
                    OrderId = order.Id,
                    ProductId = headphones.Id,
                    Quantity = 2,
                    Price = headphones.Price
                },
                new OrderItem {
                    OrderId = order.Id,
                    ProductId = smartphone.Id,
                    Quantity = 1,
                    Price = smartphone.Price
                }
            };

            await context.OrderItems.AddRangeAsync(orderItems);
            

            laptop.StockQuantity -= 1;
            headphones.StockQuantity -= 2;
            smartphone.StockQuantity -= 1;

            await context.SaveChangesAsync();
            
            Console.WriteLine("Created sample order with 3 items successfully.");
        }
        else
        {
            Console.WriteLine("Could not create sample order - required products not found in database.");
        }
    }
    else
    {
        Console.WriteLine("Sample order not created - orders already exist in database.");
    }
}
