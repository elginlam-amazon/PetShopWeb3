using System.ComponentModel.DataAnnotations;
using PetShopWeb.ViewModels;
using Xunit;

namespace PetShopWeb.Tests
{
    public class ViewModelValidationTests
    {
        static IList<ValidationResult> Validate(object model)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return results;
        }

        static bool HasErrorFor(object model, string memberName) =>
            Validate(model).Any(r => r.MemberNames.Contains(memberName));

        // CreateRoleViewModel previously imported [Required] from Microsoft.Build.Framework,
        // which is not a validation attribute, so an empty role name passed validation.
        [Fact]
        public void CreateRole_EmptyRoleName_IsInvalid()
        {
            Assert.True(HasErrorFor(new CreateRoleViewModel { RoleName = string.Empty }, nameof(CreateRoleViewModel.RoleName)));
        }

        [Fact]
        public void CreateRole_DefaultInstance_IsInvalid()
        {
            Assert.NotEmpty(Validate(new CreateRoleViewModel()));
        }

        [Fact]
        public void CreateRole_RoleNameProvided_IsValid()
        {
            Assert.Empty(Validate(new CreateRoleViewModel { RoleName = "admin" }));
        }

        [Fact]
        public void EditRole_EmptyRoleName_IsInvalid()
        {
            var results = Validate(new EditRoleViewModel { Id = "1", RoleName = string.Empty });
            Assert.Contains("Role Name is required", results.Select(r => r.ErrorMessage));
        }

        [Fact]
        public void EditRole_UsersCollectionIsInitialised()
        {
            Assert.Empty(new EditRoleViewModel().Users);
        }

        [Fact]
        public void Login_MissingCredentials_IsInvalid()
        {
            var model = new LoginViewModel();
            Assert.True(HasErrorFor(model, nameof(LoginViewModel.Email)));
            Assert.True(HasErrorFor(model, nameof(LoginViewModel.Password)));
        }

        [Fact]
        public void Login_MalformedEmail_IsInvalid()
        {
            var model = new LoginViewModel { Email = "not-an-email", Password = "Admin123" };
            Assert.True(HasErrorFor(model, nameof(LoginViewModel.Email)));
        }

        [Fact]
        public void Login_ValidCredentials_IsValid()
        {
            var model = new LoginViewModel { Email = "admin@admin.com", Password = "Admin123" };
            Assert.Empty(Validate(model));
        }

        [Fact]
        public void Register_PasswordConfirmationMismatch_IsInvalid()
        {
            var model = new RegisterViewModel
            {
                Email = "user@example.com",
                Password = "Admin123",
                ConfirmPassword = "Admin456"
            };
            Assert.Contains("Password and its confirmation do not match", Validate(model).Select(r => r.ErrorMessage));
        }

        [Fact]
        public void Register_MatchingPasswords_IsValid()
        {
            var model = new RegisterViewModel
            {
                Email = "user@example.com",
                Password = "Admin123",
                ConfirmPassword = "Admin123"
            };
            Assert.Empty(Validate(model));
        }

        [Fact]
        public void EditUser_MalformedEmail_IsInvalid()
        {
            var model = new EditUserViewModel { Id = "1", UserName = "user", Email = "nope" };
            Assert.True(HasErrorFor(model, nameof(EditUserViewModel.Email)));
        }

        [Fact]
        public void EditUser_CollectionsAreInitialised()
        {
            var model = new EditUserViewModel();
            Assert.Empty(model.Claims);
            Assert.Empty(model.Roles);
        }
    }
}
