using System.ComponentModel.DataAnnotations;

namespace PetShopWeb.ViewModels
{
    public class CreateRoleViewModel
    {
        [Required(ErrorMessage = "Role Name is required")]
        [Display(Name = "Role name")]
        public string? RoleName { get; set; }
    }
}
