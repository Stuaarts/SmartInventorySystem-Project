using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartInventorySystem.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = "Seller,Admin")]

public class SellerController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
    
}