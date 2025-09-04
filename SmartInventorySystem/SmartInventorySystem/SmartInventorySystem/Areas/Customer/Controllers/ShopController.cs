using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SmartInventorySystem.Data;
using SmartInventorySystem.Models;
using SmartInventorySystem.Models.ViewModels;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using SmartInventorySystem.Helpers;
using Serilog;
using System;

namespace SmartInventorySystem.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize(Roles = "Customer,Admin")]
    public class ShopController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Serilog.ILogger _logger;

        public ShopController(ApplicationDbContext context)
        {
            _context = context;
            _logger = Serilog.Log.ForContext<ShopController>();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var products = await _context.Products
                    .Include(p => p.Category)
                    .AsNoTracking()
                    .ToListAsync();
                
                _logger.Information("Successfully loaded {ProductCount} products for shop index", products.Count);
                return View(products);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error loading products for shop index");
                TempData["Error"] = "Error loading products. Please try again later.";
                return View(new List<Product>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> SearchProducts(string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    var allProducts = await _context.Products
                        .Include(p => p.Category)
                        .AsNoTracking()
                        .ToListAsync();
                    return PartialView("_ProductListPartial", allProducts);
                }

                var products = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.Name.Contains(searchTerm) || 
                                p.Description.Contains(searchTerm) ||
                                (p.Category != null && p.Category.Name.Contains(searchTerm)))
                    .AsNoTracking()
                    .ToListAsync();

                _logger.Debug("Search for '{SearchTerm}' returned {ProductCount} results", searchTerm, products.Count);
                return PartialView("_ProductListPartial", products);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error searching products for term: {SearchTerm}", searchTerm);
                return PartialView("_ProductListPartial", new List<Product>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var product = await _context.Products
                    .Include(p => p.Category)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == id);
                
                if (product == null)
                {
                    _logger.Warning("Product with ID {ProductId} not found", id);
                    return NotFound();
                }

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error loading product details for ID: {ProductId}", id);
                TempData["Error"] = "Error loading product details.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                var product = _context.Products
                    .AsNoTracking()
                    .FirstOrDefault(p => p.Id == productId);

                if (product == null)
                {
                    _logger.Warning("Attempt to add non-existent product {ProductId} to cart", productId);
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = false, message = "Product not found." });
                    }
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction("Index");
                }

                var existingItem = cart.FirstOrDefault(x => x.ProductId == productId);
                if (existingItem != null)
                {
                    existingItem.Quantity += quantity;
                    _logger.Information("Updated quantity for product {ProductId} in cart. New quantity: {Quantity}", 
                        productId, existingItem.Quantity);
                }
                else
                {
                    cart.Add(new CartItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Price = product.Price,
                        Quantity = quantity
                    });
                    _logger.Information("Added product {ProductId} to cart with quantity {Quantity}", 
                        productId, quantity);
                }

                HttpContext.Session.SetCart(cart);

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { 
                        success = true, 
                        message = "Item added to cart!",
                        cartItemCount = cart.Count
                    });
                }

                TempData["Success"] = "Item added to cart!";
                return RedirectToAction("Cart");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error adding product {ProductId} to cart", productId);
                
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, message = "Error adding item to cart." });
                }
                
                TempData["Error"] = "Error adding item to cart.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateCartItem(int productId, int newQty)
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                var item = cart.FirstOrDefault(x => x.ProductId == productId);
                
                if (item == null || newQty <= 0)
                {
                    _logger.Warning("Invalid cart update attempt for product {ProductId} with quantity {Quantity}", 
                        productId, newQty);
                    return Json(new { 
                        success = false,
                        message = "Invalid operation",
                        originalQuantity = item?.Quantity ?? 0
                    });
                }

                var originalQuantity = item.Quantity;
                item.Quantity = newQty;
                HttpContext.Session.SetCart(cart);

                _logger.Information("Updated cart item {ProductId} from quantity {OldQuantity} to {NewQuantity}", 
                    productId, originalQuantity, newQty);

                var product = _context.Products
                    .AsNoTracking()
                    .FirstOrDefault(p => p.Id == productId);

                if (product != null)
                {
                    var lineTotal = product.Price * newQty;
                    var cartTotal = cart.Sum(x => x.Price * x.Quantity);

                    return Json(new { 
                        success = true,
                        lineTotal = lineTotal.ToString("C"),
                        cartTotal = cartTotal.ToString("C"),
                        originalQuantity = originalQuantity
                    });
                }

                return Json(new { 
                    success = false,
                    originalQuantity = originalQuantity
                });
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error updating cart item {ProductId}", productId);
                return Json(new { 
                    success = false,
                    message = "Error updating cart item"
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveCartItem(int productId)
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                var item = cart.FirstOrDefault(x => x.ProductId == productId);
                
                if (item == null)
                {
                    _logger.Warning("Attempt to remove non-existent product {ProductId} from cart", productId);
                    return Json(new { 
                        success = false,
                        message = "Item not found in cart"
                    });
                }

                cart.Remove(item);
                HttpContext.Session.SetCart(cart);

                _logger.Information("Removed product {ProductId} from cart", productId);

                return Json(new {
                    success = true,
                    message = "Item removed from cart",
                    cartTotal = cart.Sum(x => x.Price * x.Quantity).ToString("C"),
                    cartItemCount = cart.Count
                });
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error removing product {ProductId} from cart", productId);
                return Json(new {
                    success = false,
                    message = "Error removing item from cart"
                });
            }
        }

        [HttpGet]
        public IActionResult GetCartCount()
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                return Json(new { count = cart.Count });
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error getting cart count");
                return Json(new { count = 0 });
            }
        }

        [HttpGet]
        public IActionResult Cart()
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                _logger.Debug("Displaying cart with {ItemCount} items", cart.Count);
                return View(cart);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error loading cart");
                TempData["Error"] = "Error loading your cart.";
                return View(new List<CartItem>());
            }
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            try
            {
                var cart = HttpContext.Session.GetCart();
                if (!cart.Any())
                {
                    _logger.Warning("Attempt to checkout with empty cart");
                    TempData["Error"] = "Your cart is empty";
                    return RedirectToAction("Cart");
                }

                _logger.Information("Starting checkout with {ItemCount} items in cart", cart.Count);
                return View();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error during checkout initialization");
                TempData["Error"] = "Error processing your checkout.";
                return RedirectToAction("Cart");
            }
        }
    }
}




