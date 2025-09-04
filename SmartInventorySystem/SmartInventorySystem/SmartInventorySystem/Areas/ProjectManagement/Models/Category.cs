using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SmartInventorySystem.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Category Name is required.")]
        [StringLength(100, ErrorMessage = "Category Name cannot exceed 100 characters.")]
        public string Name { get; set; }
        
    }
}