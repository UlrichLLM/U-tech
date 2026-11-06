using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shouldly;
using UTech.Infrastructure.Images;

namespace UTech.Infrastructure.Tests.Images;

public sealed class ProductImageStorageTests
{
    [Fact]
    public void Store_WhenPngIsSelected_CreatesSquareImageAndThumbnailWithRelativePaths()
    {
        var root = Path.Combine(Path.GetTempPath(), $"utech-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var sourcePath = Path.Combine(root, "source.png");
        CreatePng(sourcePath);
        var storage = new ProductImageStorage(root);

        try
        {
            var result = storage.Store(sourcePath);

            result.IsSuccess.ShouldBeTrue();
            Path.IsPathRooted(result.Value.ImagePath).ShouldBeFalse();
            result.Value.ImagePath.ShouldStartWith("images/products/");
            var imagePath = Path.Combine(root, result.Value.ImagePath.Replace('/', Path.DirectorySeparatorChar));
            var thumbnailPath = Path.Combine(
                root,
                result.Value.ThumbnailPath.Replace('/', Path.DirectorySeparatorChar));
            ReadDimensions(imagePath).ShouldBe((1024, 1024));
            ReadDimensions(thumbnailPath).ShouldBe((256, 256));

            storage.Delete(result.Value);
            File.Exists(imagePath).ShouldBeFalse();
            File.Exists(thumbnailPath).ShouldBeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Store_WhenExtensionIsUnsupported_ReturnsFailureWithoutCreatingFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), $"utech-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var sourcePath = Path.Combine(root, "source.gif");
        File.WriteAllBytes(sourcePath, [1, 2, 3]);

        try
        {
            var result = new ProductImageStorage(root).Store(sourcePath);

            result.IsSuccess.ShouldBeFalse();
            result.Error.Code.ShouldBe("Catalog.Product.InvalidImage");
            Directory.GetFiles(root).ShouldHaveSingleItem();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Store_WhenDataDirectoryCannotBeCreated_ReturnsStorageFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), $"utech-images-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var sourcePath = Path.Combine(root, "source.png");
        CreatePng(sourcePath);
        var blockedDataDirectory = Path.Combine(root, "blocked");
        File.WriteAllText(blockedDataDirectory, "not a directory");

        try
        {
            var result = new ProductImageStorage(blockedDataDirectory).Store(sourcePath);

            result.IsSuccess.ShouldBeFalse();
            result.Error.Code.ShouldBe("Catalog.Product.ImageStorageFailed");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void CreatePng(string path)
    {
        var pixels = new byte[8 * 4 * 4];
        for (var index = 3; index < pixels.Length; index += 4)
        {
            pixels[index] = byte.MaxValue;
        }

        var source = BitmapSource.Create(8, 4, 96, 96, PixelFormats.Bgra32, null, pixels, 8 * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var output = File.Create(path);
        encoder.Save(output);
    }

    private static (int Width, int Height) ReadDimensions(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        return (frame.PixelWidth, frame.PixelHeight);
    }
}
