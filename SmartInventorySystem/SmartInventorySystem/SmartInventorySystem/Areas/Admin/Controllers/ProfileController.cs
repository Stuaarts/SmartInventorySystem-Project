using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using SmartInventorySystem.Models;
using SmartInventorySystem.Models.ViewModels;
using System.IO;
using System.Threading.Tasks;

namespace SmartInventorySystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public ProfileController(UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ApplicationUser user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("User not found.");
            }
            ProfileViewModel vm = new ProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                CurrentProfilePictureUrl = user.ProfilePictureUrl
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            ApplicationUser user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("User not found.");
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            if (model.AvatarImage != null)
            {
                string folderPath = Path.Combine(_env.WebRootPath, "images", "avatars");
                Directory.CreateDirectory(folderPath);
                string fileName = user.Id + Path.GetExtension(model.AvatarImage.FileName);
                string filePath = Path.Combine(folderPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.AvatarImage.CopyToAsync(stream);
                }
                user.ProfilePictureUrl = "/images/avatars/" + fileName;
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


