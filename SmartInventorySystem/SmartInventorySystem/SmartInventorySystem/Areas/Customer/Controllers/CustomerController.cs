using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartInventorySystem.Controllers;
[Area("Customer")]
[Authorize(Roles = "Customer,Admin")]
public class CustomerController
{
    
}