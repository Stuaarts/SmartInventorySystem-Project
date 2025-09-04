using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using SmartInventorySystem.Models; // Assumes ApplicationUser has FirstName, LastName, PhoneNumber, Email, and ProfilePictureUrl properties.
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;

namespace SmartInventorySystem.Areas.Identity.Pages.Account.Manage
{
    public class ProfileModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileModel(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public ProfileInputModel Input { get; set; }

        [BindProperty]
        public IFormFile AvatarImage { get; set; }

        public string ProfilePictureUrl { get; set; }

        public class ProfileInputModel
        {
            [Required]
            [Display(Name = "First Name")]
            public string FirstName { get; set; }
            
            [Required]
            [Display(Name = "Last Name")]
            public string LastName { get; set; }
            
            [Phone]
            [Display(Name = "Phone Number")]
            public string PhoneNumber { get; set; }
            
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("User not found.");

            Input = new ProfileInputModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                Email = user.Email
            };

            ProfilePictureUrl = !string.IsNullOrEmpty(user.ProfilePictureUrl)
                ? user.ProfilePictureUrl
                : "/images/default-avatar.png";

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("User not found.");

            user.FirstName = Input.FirstName;
            user.LastName = Input.LastName;
            user.PhoneNumber = Input.PhoneNumber;
            user.Email = Input.Email;
            user.UserName = Input.Email;

            if (AvatarImage != null)
            {
                var folderPath = Path.Combine("wwwroot", "images", "avatars");
                Directory.CreateDirectory(folderPath);
                var fileName = user.Id + Path.GetExtension(AvatarImage.FileName);
                var filePath = Path.Combine(folderPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await AvatarImage.CopyToAsync(stream);
                }
                user.ProfilePictureUrl = "/images/avatars/" + fileName;
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Your profile has been updated.";
            return RedirectToPage();
        }
    }
}