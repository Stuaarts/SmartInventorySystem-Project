using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using SmartInventorySystem.Models;
using SmartInventorySystem.Models.ViewModels;
using System.IO;
using System.Threading.Tasks;

namespace SmartInventorySystem.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize(Roles = "Customer,Admin")]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public ProfileController(UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _env = env;
        }

        // GET: Customer/Profile
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("Customer user not found.");

            var vm = new ProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                CurrentProfilePictureUrl = user.ProfilePictureUrl
            };
            return View(vm);
        }

        // POST: Customer/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("Customer user not found.");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Update basic fields
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;

            // If user uploaded a file
            if (model.AvatarImage != null)
            {
                var folderPath = Path.Combine(_env.WebRootPath, "images");
                Directory.CreateDirectory(folderPath);

                var fileName = user.Id + Path.GetExtension(model.AvatarImage.FileName);
                var filePath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.AvatarImage.CopyToAsync(stream);
                }

                // Adiciona query string para forçar o refresh da imagem (evitando cache)
                user.ProfilePictureUrl = "/images/" + fileName + "?v=" + DateTime.Now.Ticks;
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(model);
            }

            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }
    }
}
