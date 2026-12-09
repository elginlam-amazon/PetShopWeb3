using Microsoft.EntityFrameworkCore;
using PetShopWeb.Data;
using PetShopWeb.Models;
using PetShopWeb.Repositories.AnimalRepository;
using PetShopWeb.Repositories.CategoryRepository;
using PetShopWeb.Repositories.CommentRepository;
using Xunit;

namespace PetShopWeb.Tests
{
    /// <summary>
    /// Exercises the data access layer against the in-memory provider with the same
    /// lazy-loading-proxies configuration Program.cs registers.
    /// </summary>
    public class RepositoryTests
    {
        readonly string _databaseName = Guid.NewGuid().ToString();

        PetShopContext NewContext()
        {
            var options = new DbContextOptionsBuilder<PetShopContext>()
                .UseInMemoryDatabase(_databaseName)
                .UseLazyLoadingProxies()
                .Options;
            return new PetShopContext(options);
        }

        static Animal NewAnimal(string name, int categoryId = 1) => new()
        {
            Name = name,
            Age = 3,
            Description = $"A {name}",
            ImagePath = $"~/photos/{name}.jpg",
            CategoryId = categoryId
        };

        [Fact]
        public void AddNewAnimal_ThenGetAnimalById_RoundTripsTheAnimal()
        {
            using (var ctx = NewContext())
                new AnimalRepository(ctx).AddNewAnimal(NewAnimal("Dog"));

            using (var ctx = NewContext())
            {
                var stored = Assert.Single(new AnimalRepository(ctx).GetAnimals());
                Assert.Equal("Dog", stored.Name);
                Assert.Equal(3, stored.Age);

                var byId = new AnimalRepository(ctx).GetAnimalById(stored.Id);
                Assert.NotNull(byId);
                Assert.Equal("Dog", byId!.Name);
            }
        }

        [Fact]
        public void AddNewAnimal_Null_DoesNotThrowAndStoresNothing()
        {
            using var ctx = NewContext();
            var repository = new AnimalRepository(ctx);

            repository.AddNewAnimal(null!);

            Assert.Empty(repository.GetAnimals());
        }

        [Fact]
        public void GetAnimalById_UnknownId_ReturnsNull()
        {
            using var ctx = NewContext();
            Assert.Null(new AnimalRepository(ctx).GetAnimalById(12345));
        }

        [Fact]
        public void UpdateAnimal_OverwritesFieldsAndPrefixesImagePath()
        {
            int id;
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog"));
                id = repository.GetAnimals().Single().Id;
            }

            using (var ctx = NewContext())
            {
                new AnimalRepository(ctx).UpdateAnimal(id, new Animal
                {
                    Name = "Wolf",
                    Age = 7,
                    Description = "A wolf",
                    ImagePath = "wolf.jpg"
                });
            }

            using (var ctx = NewContext())
            {
                var updated = new AnimalRepository(ctx).GetAnimalById(id);
                Assert.NotNull(updated);
                Assert.Equal("Wolf", updated!.Name);
                Assert.Equal(7, updated.Age);
                Assert.Equal("A wolf", updated.Description);
                Assert.Equal("~/photos/wolf.jpg", updated.ImagePath);
            }
        }

        [Fact]
        public void UpdateAnimal_UnknownId_IsANoOp()
        {
            using (var ctx = NewContext())
                new AnimalRepository(ctx).AddNewAnimal(NewAnimal("Dog"));

            using (var ctx = NewContext())
                new AnimalRepository(ctx).UpdateAnimal(999, NewAnimal("Wolf"));

            using (var ctx = NewContext())
                Assert.Equal("Dog", new AnimalRepository(ctx).GetAnimals().Single().Name);
        }

        [Fact]
        public void DeleteAnimal_RemovesTheAnimal()
        {
            int id;
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog"));
                id = repository.GetAnimals().Single().Id;
            }

            using (var ctx = NewContext())
                new AnimalRepository(ctx).DeleteAnimal(id);

            using (var ctx = NewContext())
                Assert.Empty(new AnimalRepository(ctx).GetAnimals());
        }

        [Fact]
        public void DeleteAnimal_UnknownId_IsANoOp()
        {
            using (var ctx = NewContext())
                new AnimalRepository(ctx).AddNewAnimal(NewAnimal("Dog"));

            using (var ctx = NewContext())
                new AnimalRepository(ctx).DeleteAnimal(999);

            using (var ctx = NewContext())
                Assert.Single(new AnimalRepository(ctx).GetAnimals());
        }

        [Fact]
        public void GetMostReviewedAnimals_OrdersByCommentCountAndHonoursTheLimit()
        {
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Quiet"));
                repository.AddNewAnimal(NewAnimal("Popular"));
                repository.AddNewAnimal(NewAnimal("Average"));
            }

            using (var ctx = NewContext())
            {
                var animals = new AnimalRepository(ctx).GetAnimals().ToDictionary(a => a.Name!, a => a.Id);
                var comments = new CommentRepository(ctx);
                comments.AddComment(animals["Popular"], "first");
                comments.AddComment(animals["Popular"], "second");
                comments.AddComment(animals["Popular"], "third");
                comments.AddComment(animals["Average"], "only one");
            }

            using (var ctx = NewContext())
            {
                var ranked = new AnimalRepository(ctx).GetMostReviewedAnimals(2).ToList();

                Assert.Equal(2, ranked.Count);
                Assert.Equal("Popular", ranked[0].Name);
                Assert.Equal("Average", ranked[1].Name);
            }
        }

        [Fact]
        public void GetCategories_ReturnsTheSeededCategories()
        {
            using var ctx = NewContext();
            ctx.Database.EnsureCreated();

            var names = new CategoryRepository(ctx).GetCategories().Select(c => c.Name).ToList();

            Assert.Equal(5, names.Count);
            Assert.Contains("Mammal", names);
            Assert.Contains("Birds", names);
            Assert.Contains("Fish", names);
            Assert.Contains("Reptiles", names);
            Assert.Contains("Amphibians", names);
        }

        // Relies on lazy-loading proxies populating Category.Animals.
        [Fact]
        public void GetAnimalsByCategory_ReturnsOnlyThatCategorysAnimals()
        {
            using (var ctx = NewContext())
            {
                ctx.Categories!.Add(new Category { Id = 1, Name = "Mammal" });
                ctx.Categories!.Add(new Category { Id = 2, Name = "Birds" });
                ctx.SaveChanges();

                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog", categoryId: 1));
                repository.AddNewAnimal(NewAnimal("Eagle", categoryId: 2));
            }

            using (var ctx = NewContext())
            {
                var mammals = new CategoryRepository(ctx).GetAnimalsByCategory(1).ToList();

                Assert.Single(mammals);
                Assert.Equal("Dog", mammals[0].Name);
            }
        }

        [Fact]
        public void GetAnimalsByCategory_UnknownCategory_FallsBackToAllAnimals()
        {
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog", categoryId: 1));
                repository.AddNewAnimal(NewAnimal("Eagle", categoryId: 2));
            }

            using (var ctx = NewContext())
                Assert.Equal(2, new CategoryRepository(ctx).GetAnimalsByCategory(999).Count());
        }

        [Fact]
        public void AddComment_StoresTheCommentAgainstTheAnimal()
        {
            int animalId;
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog"));
                animalId = repository.GetAnimals().Single().Id;
            }

            using (var ctx = NewContext())
                new CommentRepository(ctx).AddComment(animalId, "Such a good dog");

            using (var ctx = NewContext())
            {
                var comment = Assert.Single(ctx.Comments!);
                Assert.Equal("Such a good dog", comment.CommentText);
                Assert.Equal(animalId, comment.AnimalId);
            }
        }

        // Relies on lazy-loading proxies populating Animal.Comments.
        [Fact]
        public void IsCommentExist_DistinguishesStoredFromUnstoredComments()
        {
            int animalId;
            using (var ctx = NewContext())
            {
                var repository = new AnimalRepository(ctx);
                repository.AddNewAnimal(NewAnimal("Dog"));
                animalId = repository.GetAnimals().Single().Id;
            }

            using (var ctx = NewContext())
                new CommentRepository(ctx).AddComment(animalId, "Such a good dog");

            using (var ctx = NewContext())
            {
                var repository = new CommentRepository(ctx);
                Assert.True(repository.IsCommentExist(animalId, "Such a good dog"));
                Assert.False(repository.IsCommentExist(animalId, "Never said this"));
            }
        }

        [Fact]
        public void IsCommentExist_UnknownAnimal_ReturnsFalse()
        {
            using var ctx = NewContext();
            Assert.False(new CommentRepository(ctx).IsCommentExist(12345, "anything"));
        }
    }
}
