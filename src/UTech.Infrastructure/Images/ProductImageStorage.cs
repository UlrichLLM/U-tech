using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UTech.Application.Abstractions;
using UTech.Application.Features.Catalog;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Images;

public sealed class ProductImageStorage(string dataDirectory) : IProductImageStorage
{
    private const int ImageSize = 1024;
    private const int ThumbnailSize = 256;
    private const long MaximumSourceBytes = 20 * 1024 * 1024;
    private const long MaximumPixelCount = 20_000_000;
    private const string InvalidImageCode = "Catalog.Product.InvalidImage";
    private const string InvalidImageMessage = "Sélectionnez une image JPEG ou PNG valide.";

    private readonly string _dataDirectory = Path.GetFullPath(dataDirectory);

    public Result<ProductImageFiles> Store(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)
            || !string.Equals(Path.GetExtension(sourcePath), ".jpg", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Path.GetExtension(sourcePath), ".jpeg", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Path.GetExtension(sourcePath), ".png", StringComparison.OrdinalIgnoreCase))
        {
            return InvalidImage();
        }

        ProductImageFiles? files = null;
        try
        {
            var sourceInfo = new FileInfo(sourcePath);
            if (!sourceInfo.Exists || sourceInfo.Length is <= 0 or > MaximumSourceBytes)
            {
                return InvalidImage();
            }

            using var sourceStream = File.OpenRead(sourcePath);
            var decoder = BitmapDecoder.Create(
                sourceStream,
                BitmapCreateOptions.DelayCreation,
                BitmapCacheOption.None);
            if (decoder.Frames.Count == 0)
            {
                return InvalidImage();
            }

            var source = decoder.Frames[0];
            if (source.PixelWidth <= 0
                || source.PixelHeight <= 0
                || (long)source.PixelWidth * source.PixelHeight > MaximumPixelCount)
            {
                return InvalidImage();
            }

            var side = Math.Min(source.PixelWidth, source.PixelHeight);
            var square = new CroppedBitmap(
                source,
                new Int32Rect(
                    (source.PixelWidth - side) / 2,
                    (source.PixelHeight - side) / 2,
                    side,
                    side));
            var imageBytes = EncodeJpeg(Resize(square, ImageSize));
            var thumbnailBytes = EncodeJpeg(Resize(square, ThumbnailSize));

            var fileId = Guid.NewGuid().ToString("N");
            files = new ProductImageFiles(
                $"images/products/{fileId}.jpg",
                $"images/products/{fileId}-thumb.jpg");
            var imagePath = ResolvePath(files.ImagePath);
            var thumbnailPath = ResolvePath(files.ThumbnailPath);
            Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);
            File.WriteAllBytes(imagePath, imageBytes);
            File.WriteAllBytes(thumbnailPath, thumbnailBytes);
            return Result<ProductImageFiles>.Success(files);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException)
        {
            if (files is not null)
            {
                Delete(files);
            }

            return Result<ProductImageFiles>.Failure(new Error(
                "Catalog.Product.ImageStorageFailed",
                "Product image storage failed."));
        }
        catch (Exception exception) when (exception is NotSupportedException
            or ArgumentException
            or InvalidOperationException
            or FileFormatException)
        {
            if (files is not null)
            {
                Delete(files);
            }

            return InvalidImage();
        }
    }

    public void Delete(ProductImageFiles image)
    {
        DeleteIfExists(ResolvePath(image.ImagePath));
        DeleteIfExists(ResolvePath(image.ThumbnailPath));
    }

    public string GetAbsolutePath(string relativePath) => ResolvePath(relativePath);

    private static TransformedBitmap Resize(BitmapSource source, int size)
    {
        var bitmap = new TransformedBitmap(
            source,
            new ScaleTransform((double)size / source.PixelWidth, (double)size / source.PixelHeight));
        bitmap.Freeze();
        return bitmap;
    }

    private static byte[] EncodeJpeg(BitmapSource bitmap)
    {
        var encoder = new JpegBitmapEncoder { QualityLevel = 90 };
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }

    private string ResolvePath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidOperationException("Product image paths must be relative.");
        }

        var fullPath = Path.GetFullPath(Path.Combine(_dataDirectory, relativePath));
        var rootPrefix = _dataDirectory.TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Product image path escaped the data directory.");
        }

        return fullPath;
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static Result<ProductImageFiles> InvalidImage() =>
        Result<ProductImageFiles>.Failure(new Error(InvalidImageCode, InvalidImageMessage));
}
