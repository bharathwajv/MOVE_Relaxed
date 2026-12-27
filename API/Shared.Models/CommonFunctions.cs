using System.Collections.Generic;

namespace Shared.Models;

public static class CommonFunctions
{
    public static bool IsValidImageFile(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return false;

        // Normalize extension to lowercase
        extension = extension.ToLowerInvariant();

        // Define allowed image extensions
        var allowedExtensions = new HashSet<string>
        {
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tiff", ".svg"
        };

        return allowedExtensions.Contains(extension);
    }
}