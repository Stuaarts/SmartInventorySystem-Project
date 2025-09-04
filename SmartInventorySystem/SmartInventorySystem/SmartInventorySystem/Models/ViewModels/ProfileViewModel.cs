using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SmartInventorySystem.Models.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "O primeiro nome é obrigatório.")]
        public string FirstName { get; set; }
        
        [Required(ErrorMessage = "O sobrenome é obrigatório.")]
        public string LastName { get; set; }
        
        [EmailAddress]
        public string Email { get; set; }
        
        public string CurrentProfilePictureUrl { get; set; }
        
        public IFormFile AvatarImage { get; set; }
    }
}