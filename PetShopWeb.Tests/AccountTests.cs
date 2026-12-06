using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace PetShopWeb.Tests
{
    public class AccountTests : IClassFixture<PetShopWebFactory>
    {
        private readonly PetShopWebFactory _factory;

        public AccountTests(PetShopWebFactory factory)
        {
            _factory = factory;
        }

        private static Task<HttpResponseMessage> PostFormAsync(HttpClient client, string url, Dictionary<string, string> fields) =>
            client.PostAsync(url, new FormUrlEncodedContent(fields));

        private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
            PostFormAsync(client, "/Account/Login", new()
            {
                ["Email"] = email,
                ["Password"] = password,
                ["RememberMe"] = "false"
            });

        private async Task<HttpClient> CreateAdminClientAsync()
        {
            var client = _factory.CreateClientWithoutRedirects();
            var response = await LoginAsync(client, PetShopWebFactory.AdminEmail, PetShopWebFactory.AdminPassword);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }

        [Fact]
        public async Task Startup_SeedsAdminUserInAdminRole()
        {
            using var scope = _factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            var admin = await userManager.FindByEmailAsync(PetShopWebFactory.AdminEmail);

            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin, "admin"));
        }

        [Fact]
        public async Task Login_WithValidCredentials_RedirectsToHomePage()
        {
            var client = _factory.CreateClientWithoutRedirects();

            var response = await LoginAsync(client, PetShopWebFactory.AdminEmail, PetShopWebFactory.AdminPassword);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/", response.Headers.Location?.OriginalString);
        }

        [Fact]
        public async Task Login_WithWrongPassword_ShowsError()
        {
            var client = _factory.CreateClientWithoutRedirects();

            var response = await LoginAsync(client, PetShopWebFactory.AdminEmail, "WrongPassword1");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Email or password are incorrect", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task Register_NewUser_CreatesUserAndSignsIn()
        {
            var client = _factory.CreateClientWithoutRedirects();
            const string email = "new.user@petshop.test";

            var response = await PostFormAsync(client, "/Account/Register", new()
            {
                ["Email"] = email,
                ["Password"] = "NewUser123",
                ["ConfirmPassword"] = "NewUser123"
            });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/", response.Headers.Location?.OriginalString);
            Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".AspNetCore.Identity.Application="));

            using var scope = _factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            Assert.NotNull(await userManager.FindByEmailAsync(email));
        }

        [Fact]
        public async Task Register_WithMismatchedConfirmation_DoesNotCreateUser()
        {
            var client = _factory.CreateClientWithoutRedirects();
            const string email = "mismatch@petshop.test";

            var response = await PostFormAsync(client, "/Account/Register", new()
            {
                ["Email"] = email,
                ["Password"] = "NewUser123",
                ["ConfirmPassword"] = "Different123"
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var scope = _factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            Assert.Null(await userManager.FindByEmailAsync(email));
        }

        [Fact]
        public async Task RolesManager_Anonymous_RedirectsToLogin()
        {
            var client = _factory.CreateClientWithoutRedirects();

            var response = await client.GetAsync("/Account/RolesManager");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith("http://localhost/Account/Login", response.Headers.Location?.ToString());
        }

        [Fact]
        public async Task RolesManager_Admin_ListsAdminRole()
        {
            var client = await CreateAdminClientAsync();

            var response = await client.GetAsync("/Account/RolesManager");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(">admin<", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task CreateRole_WithName_CreatesRole()
        {
            var client = await CreateAdminClientAsync();

            var response = await PostFormAsync(client, "/Account/CreateRole", new() { ["RoleName"] = "moderator" });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Account/RolesManager", response.Headers.Location?.OriginalString);
            using var scope = _factory.Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            Assert.True(await roleManager.RoleExistsAsync("moderator"));
        }

        [Fact]
        public async Task CreateRole_WithoutName_IsRejectedByValidation()
        {
            var client = await CreateAdminClientAsync();
            using var scope = _factory.Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            int rolesBefore = roleManager.Roles.Count();

            var response = await PostFormAsync(client, "/Account/CreateRole", new() { ["RoleName"] = "" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("The RoleName field is required.", await response.Content.ReadAsStringAsync());
            Assert.Equal(rolesBefore, roleManager.Roles.Count());
        }

        [Fact]
        public async Task EditUsersInRole_SkipsUsersThatNoLongerExist()
        {
            var client = await CreateAdminClientAsync();
            using var scope = _factory.Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            await roleManager.CreateAsync(new IdentityRole("keeper"));
            var role = await roleManager.FindByNameAsync("keeper");
            var user = new IdentityUser { UserName = "keeper@petshop.test", Email = "keeper@petshop.test" };
            Assert.True((await userManager.CreateAsync(user, "Keeper123")).Succeeded);

            var response = await PostFormAsync(client, $"/Account/EditUsersInRole?roleId={role!.Id}", new()
            {
                ["[0].UserId"] = "missing-user-id",
                ["[0].IsSelected"] = "true",
                ["[1].UserId"] = user.Id,
                ["[1].IsSelected"] = "true"
            });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            using var verifyScope = _factory.Services.CreateScope();
            var verifyUserManager = verifyScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var reloaded = await verifyUserManager.FindByIdAsync(user.Id);
            Assert.True(await verifyUserManager.IsInRoleAsync(reloaded!, "keeper"));
        }
    }
}
