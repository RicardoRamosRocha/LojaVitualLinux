using System.Reflection;
using LojaVirtual.Controllers;
using LojaVirtual.Data;
using LojaVirtual.Models;
using LojaVirtual.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Xunit;

namespace LojaVirtual.Tests;

public sealed class ProductsControllerTests
{
    [Fact]
    public async Task DeleteMedia_removes_media_and_redirects_to_its_product_edit_page()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();
        context.Products.Add(new Product { Id = 42, Name = "Brinco" });
        context.ProductMedias.Add(new ProductMedia
        {
            Id = 7,
            ProductId = 42,
            Type = "image",
            Url = "https://res.cloudinary.com/vnrcuol7/image/upload/v123/angel-acessorios/products/42/photo.png"
        });
        await context.SaveChangesAsync();

        var storage = new RecordingStorage();
        var controller = CreateController(context, storage);

        var result = await controller.DeleteMedia(7);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ProductsController.Edit), redirect.ActionName);
        Assert.Equal(42, redirect.RouteValues!["id"]);
        Assert.Null(await context.ProductMedias.SingleOrDefaultAsync(media => media.Id == 7));
        Assert.Equal("angel-acessorios/products/42/photo", Assert.Single(storage.DeletedPublicIds));
    }

    [Fact]
    public void DeleteMedia_requires_post_and_antiforgery()
    {
        var method = typeof(ProductsController).GetMethod(nameof(ProductsController.DeleteMedia))!;

        Assert.NotNull(method.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    private static AppDbContext CreateContext(SqliteConnection connection) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options);

    private static ProductsController CreateController(AppDbContext context, RecordingStorage storage) =>
        new(
            context,
            new TestWebHostEnvironment(),
            new ProductImageService(storage),
            Options.Create(new CloudinaryOptions { CloudName = "vnrcuol7" }));

    private sealed class RecordingStorage : IImageStorage
    {
        public List<string> DeletedPublicIds { get; } = [];

        public Task<StoredImage> UploadAsync(IFormFile file, string folder, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
        {
            DeletedPublicIds.Add(publicId);
            return Task.CompletedTask;
        }
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = nameof(ProductsControllerTests);
        public string EnvironmentName { get; set; } = "Test";
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
