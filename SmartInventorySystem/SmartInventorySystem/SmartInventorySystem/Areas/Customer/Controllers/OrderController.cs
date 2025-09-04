using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartInventorySystem.Data;
using SmartInventorySystem.Models;


namespace SmartInventorySystem.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize(Roles = "Customer,Admin")]

    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrderController(ApplicationDbContext context)
        {
            _context = context;
        }


        public IActionResult Create()
        {
            var products = _context.Products.ToList();

            if (products == null || !products.Any())
            {
                var errorModel = new ErrorViewModel { RequestId = "No products available to order." };
                return View("Error", errorModel);
            }

            ViewData["Products"] = products;
            return View();
        }



        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order order, int[] productIds, int[] quantities)
        {
            if (productIds.Length == 0)
            {
                TempData["Error"] = "Please select at least one product before placing an order!";
                ViewData["Products"] = _context.Products.ToList();
                return View(order);
            }

            order.OrderDate = DateTime.UtcNow;

            List<string> stockErrors = new List<string>();
            for (int i = 0; i < productIds.Length; i++)
            {
                var product = await _context.Products.FindAsync(productIds[i]);
                if (product == null || product.StockQuantity < quantities[i])
                {
                    stockErrors.Add($"Not enough stock for '{product?.Name ?? "Unknown Product"}' (Available: {product?.StockQuantity ?? 0}, Requested: {quantities[i]})!");
                }
            }

    
            if (stockErrors.Any())
            {
                TempData["Error"] = string.Join("<br>", stockErrors);
                return RedirectToAction(nameof(Create));
            }

         
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

     
            for (int i = 0; i < productIds.Length; i++)
            {
                var product = await _context.Products.FindAsync(productIds[i]);
                if (product != null)
                {
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = product.Id,
                        Quantity = quantities[i],
                        Price = product.Price
                    });

                    product.StockQuantity -= quantities[i];  
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"✅ Order placed successfully! Order Number: {order.OrderNumber}";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

      
            var torontoTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, 
                TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"));

    
            order.History += $"\n[{torontoTime:yyyy-MM-dd HH:mm:ss}] Status changed to {newStatus}";

      
            order.Status = newStatus;

            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }




        

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
        
     
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .ToListAsync();

            return View(orders);
        }

    }
}