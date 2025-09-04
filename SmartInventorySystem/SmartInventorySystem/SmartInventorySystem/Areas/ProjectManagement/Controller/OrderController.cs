using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SmartInventorySystem.Data;
using SmartInventorySystem.Models;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System;

namespace SmartInventorySystem.Areas.ProjectManagement.Controllers
{
    [Area("ProjectManagement")]
    [Authorize(Roles = "Seller,Admin")]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrderController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /ProjectManagement/Order
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .AsNoTracking()
                .ToListAsync();

            return View(orders); 
            // => Areas/ProjectManagement/Views/Order/Index.cshtml
        }

        // GET: /ProjectManagement/Order/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
            // => Areas/ProjectManagement/Views/Order/Details.cshtml
        }

        // GET: /ProjectManagement/Order/Create
        public IActionResult Create()
        {
            // Could show a form to place a new order
            return View();
            // => Areas/ProjectManagement/Views/Order/Create.cshtml
        }

        // POST: /ProjectManagement/Order/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order model, int[] productIds, int[] quantities)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Example logic to add an order
            // Assign default or user-based fields as needed
            model.OrderDate = DateTime.UtcNow;
            model.Status = OrderStatus.Pending;

            // Save the order
            _context.Orders.Add(model);
            await _context.SaveChangesAsync();

            // If you have an OrderItems table
            if (productIds.Length > 0 && productIds.Length == quantities.Length)
            {
                for (int i = 0; i < productIds.Length; i++)
                {
                    var product = await _context.Products.FindAsync(productIds[i]);
                    if (product == null) continue;

                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = model.Id,
                        ProductId = product.Id,
                        Quantity = quantities[i],
                        Price = product.Price
                    });

                    // Decrement stock if needed
                    product.StockQuantity -= quantities[i];
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Order created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // (Optional) for updating order status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus newStatus)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            order.Status = newStatus;
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Order #{order.OrderNumber} status updated.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        // (Optional) for editing an existing order
        // GET: /ProjectManagement/Order/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
            // => Areas/ProjectManagement/Views/Order/Edit.cshtml
        }

        // POST: /ProjectManagement/Order/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Order updatedOrder)
        {
            if (id != updatedOrder.Id) return BadRequest();

            if (!ModelState.IsValid) return View(updatedOrder);

            var dbOrder = await _context.Orders.FindAsync(id);
            if (dbOrder == null) return NotFound();

            // Update fields
            dbOrder.CustomerName = updatedOrder.CustomerName;
            dbOrder.CustomerEmail = updatedOrder.CustomerEmail;
            // etc.

            // Save changes
            _context.Orders.Update(dbOrder);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Order #{dbOrder.OrderNumber} updated.";
            return RedirectToAction(nameof(Index));
        }

        // (Optional) for deleting an order
        // GET: /ProjectManagement/Order/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
            // => Areas/ProjectManagement/Views/Order/Delete.cshtml
        }

        // POST: /ProjectManagement/Order/DeleteConfirmed/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Order removed.";
            return RedirectToAction(nameof(Index));
        }
    }
}
