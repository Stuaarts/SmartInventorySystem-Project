using System.ComponentModel.DataAnnotations;

namespace SmartInventorySystem.Models.ViewModels
{
    public class UserEditViewModel
    {
        public string UserId { get; set; }
        [EmailAddress]
        public string Email { get; set; }
        public bool EmailConfirmed { get; set; }
        
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }
}