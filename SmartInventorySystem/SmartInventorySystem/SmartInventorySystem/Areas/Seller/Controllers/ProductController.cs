using Microsoft.AspNetCore.Mvc; 
using Microsoft.AspNetCore.Mvc.Rendering; 
using Microsoft.EntityFrameworkCore; 
using System; using System.Linq; using System.Threading.Tasks; 
using Microsoft.AspNetCore.Authorization; 
using Microsoft.AspNetCore.Http; using System.IO; 
using SmartInventorySystem.Data; 
using SmartInventorySystem.Models;

namespace SmartInventorySystem.Controllers 
{ [Area("Seller")] [Authorize(Roles = "Seller,Admin")] public class ProductController : Controller { private readonly ApplicationDbContext _context; private const string ProductImageFolder = "images/products";
        
    public ProductController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string search, int? categoryId, string sortOrder)
    {
        ViewData["NameSortParam"] = String.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["PriceSortParam"] = sortOrder == "price_asc" ? "price_desc" : "price_asc";
        ViewData["StockSortParam"] = sortOrder == "stock_asc" ? "stock_desc" : "stock_asc";

        ViewData["Categories"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name");

        var products = _context.Products.Include(p => p.Category).AsQueryable();

        if (!String.IsNullOrEmpty(search))
        {
            products = products.Where(p => p.Name.Contains(search) || p.Category.Name.Contains(search));
        }

        if (categoryId.HasValue && categoryId > 0)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        switch (sortOrder)
        {
            case "name_desc":
                products = products.OrderByDescending(p => p.Name);
                break;
            case "price_asc":
                products = products.OrderBy(p => p.Price);
                break;
            case "price_desc":
                products = products.OrderByDescending(p => p.Price);
                break;
            case "stock_asc":
                products = products.OrderBy(p => p.StockQuantity);
                break;
            case "stock_desc":
                products = products.OrderByDescending(p => p.StockQuantity);
                break;
            default:
                products = products.OrderBy(p => p.Name);
                break;
        }

        var productList = await products.ToListAsync();

        ViewData["LowStockWarning"] = productList.Any(p => p.StockQuantity < 10)
            ? " Warning: Some products have low stock!"
            : null;

        return View(productList);
    }

    public async Task<IActionResult> Create()
    {
        var categories = await _context.Categories.ToListAsync();

        if (!categories.Any())
        {
            Console.WriteLine("No categories found in database! Please add some.");
        }
        else
        {
            Console.WriteLine($"Loaded {categories.Count} categories.");
        }

        ViewData["Categories"] = new SelectList(categories, "Id", "Name");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Price,StockQuantity,CategoryId")] Product product, IFormFile ImageFile)
    {
        Console.WriteLine("POST Create method called.");
        Console.WriteLine($"Received CategoryId: {product.CategoryId}");

        // Process image file only if one is provided.
        if (ImageFile != null && ImageFile.Length > 0)
        {
            if (ImageFile.Length > 2 * 1024 * 1024)
            {
                ModelState.AddModelError("ImageUrl", "File size must not exceed 2MB.");
            }
            else
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", ProductImageFolder);
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }
                var fileExtension = Path.GetExtension(ImageFile.FileName);
                var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }

                // Set the relative path in the product
                product.ImageUrl = $"/{ProductImageFolder}/{uniqueFileName}";
            }
        }
        // If ImageFile is null, no errors are added, so the default value defined in Product.cs remains.

        if (!ModelState.IsValid)
        {
            Console.WriteLine("Model is NOT valid!");
            foreach (var error in ModelState)
            {
                foreach (var err in error.Value.Errors)
                {
                    Console.WriteLine($"Validation error in {error.Key}: {err.ErrorMessage}");
                }
            }

            // Ensure categories are repopulated when returning the view
            ViewData["Categories"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        Console.WriteLine("Model is valid. Saving product: " + product.Name);
        _context.Add(product);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        ViewData["Categories"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,StockQuantity,CategoryId,ImageUrl")] Product product, IFormFile ImageFile)
    {
        if (id != product.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewData["Categories"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
            return View(product);
        }

        try
        {
            // If a new image file is uploaded, process it; otherwise, retain the existing ImageUrl
            if (ImageFile != null && ImageFile.Length > 0)
            {
                if (ImageFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("ImageUrl", "File size must not exceed 2MB.");
                    ViewData["Categories"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name", product.CategoryId);
                    return View(product);
                }

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", ProductImageFolder);
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }
                var fileExtension = Path.GetExtension(ImageFile.FileName);
                var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }

                product.ImageUrl = $"/{ProductImageFolder}/{uniqueFileName}";
            }

            _context.Update(product);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Products.Any(e => e.Id == product.Id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        Console.WriteLine($"🛑 Attempting to delete Product ID: {id}");

        var product = await _context.Products
            .Include(p => p.OrderItems)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            Console.WriteLine("Product not found!");
            TempData["Error"] = "Product not found!";
            return NotFound();
        }

        if (product.OrderItems != null && product.OrderItems.Any())
        {
            Console.WriteLine($"Cannot delete Product '{product.Name}' as it is linked to existing orders!");
            TempData["Error"] = $"Product '{product.Name}' cannot be deleted as it is part of existing orders.";
            return RedirectToAction(nameof(Index));
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        Console.WriteLine($"Product '{product.Name}' successfully deleted.");
        TempData["Success"] = $"Product '{product.Name}' was successfully deleted.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> LowStock()
    {
        var lowStockProducts = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.StockQuantity < 10)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        return View(lowStockProducts);
    }

    [HttpPost]
    public async Task<IActionResult> RestockProduct(int id, int quantity)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }

        if (quantity <= 0)
        {
            TempData["Error"] = "Quantity must be greater than zero.";
            return RedirectToAction(nameof(LowStock));
        }

        product.StockQuantity += quantity;
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{product.Name} has been restocked!";
        return RedirectToAction(nameof(LowStock));
    }
}
}
