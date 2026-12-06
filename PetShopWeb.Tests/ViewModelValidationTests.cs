using System.ComponentModel.DataAnnotations;
using PetShopWeb.ViewModels;

namespace PetShopWeb.Tests
{
    public class ViewModelValidationTests
    {
        private static bool IsValid(object model) =>
            Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), validateAllProperties: true);

        [Fact]
        public void CreateRoleViewModel_RequiresRoleName()
        {
            Assert.False(IsValid(new CreateRoleViewModel { RoleName = null }));
            Assert.True(IsValid(new CreateRoleViewModel { RoleName = "moderator" }));
        }
    }
}
