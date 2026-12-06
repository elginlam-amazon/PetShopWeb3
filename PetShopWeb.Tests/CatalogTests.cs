using System.Net;

namespace PetShopWeb.Tests
{
    public class CatalogTests : IClassFixture<PetShopWebFactory>
    {
        private readonly PetShopWebFactory _factory;

        public CatalogTests(PetShopWebFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task HomePage_ShowsMostReviewedAnimal()
        {
            var response = await _factory.CreateClient().GetAsync("/");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            // Dog has the most seeded comments.
            Assert.Contains(">Dog<", html);
        }

        [Fact]
        public async Task ShowCatalog_WithoutCategory_ListsAllAnimals()
        {
            var response = await _factory.CreateClient().GetAsync("/Catalog/ShowCatalog");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains(">Dog<", html);
            Assert.Contains(">Eagle<", html);
            Assert.Contains(">Salamander<", html);
        }

        [Fact]
        public async Task ShowCatalog_WithCategory_ListsOnlyThatCategory()
        {
            // Category 2 (Birds) is loaded through the lazy-loading Category.Animals navigation.
            var response = await _factory.CreateClient().GetAsync("/Catalog/ShowCatalog/2");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains(">Eagle<", html);
            Assert.Contains(">Ostrich<", html);
            Assert.DoesNotContain(">Dog<", html);
            Assert.DoesNotContain(">Crocodile<", html);
        }
    }
}
