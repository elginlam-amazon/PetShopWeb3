using Microsoft.AspNetCore.Http;
using PetShopWeb.Attributes;
using Xunit;

namespace PetShopWeb.Tests
{
    public class ImageExtensionAttributeTests
    {
        static readonly ImageExtensionAttribute Attribute =
            new(new[] { "png", "jpg", "jpeg", "webp", "raw", "svg" });

        [Theory]
        [InlineData("~/photos/dog.jpg")]
        [InlineData("~/photos/dog.png")]
        [InlineData("cat.jpeg")]
        [InlineData("shark.webp")]
        [InlineData("icon.svg")]
        [InlineData("scan.raw")]
        public void IsValid_AllowedExtension_ReturnsTrue(string path)
        {
            Assert.True(Attribute.IsValid(path));
        }

        [Theory]
        [InlineData("~/photos/DOG.JPG")]
        [InlineData("~/photos/dog.PnG")]
        public void IsValid_ExtensionCasingIsIgnored(string path)
        {
            Assert.True(Attribute.IsValid(path));
        }

        [Theory]
        [InlineData("~/photos/dog.gif")]
        [InlineData("~/photos/dog.exe")]
        [InlineData("dog.jpg.exe")]
        public void IsValid_DisallowedExtension_ReturnsFalse(string path)
        {
            Assert.False(Attribute.IsValid(path));
        }

        [Fact]
        public void IsValid_PathWithoutExtension_ReturnsFalse()
        {
            Assert.False(Attribute.IsValid("dog"));
        }

        [Fact]
        public void IsValid_Null_ReturnsFalse()
        {
            Assert.False(Attribute.IsValid(null));
        }

        [Fact]
        public void IsValid_ValueThatIsNeitherStringNorFormFile_ReturnsFalse()
        {
            Assert.False(Attribute.IsValid(42));
        }

        [Fact]
        public void IsValid_FormFile_UsesFileName()
        {
            var allowed = new FormFile(Stream.Null, 0, 0, "photo", "dog.png");
            var disallowed = new FormFile(Stream.Null, 0, 0, "photo", "dog.gif");

            Assert.True(Attribute.IsValid(allowed));
            Assert.False(Attribute.IsValid(disallowed));
        }
    }
}
