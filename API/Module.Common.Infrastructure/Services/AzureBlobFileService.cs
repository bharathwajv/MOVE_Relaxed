using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Module.Common.Core.Entities;
using Module.Common.Core.Enums;
using Module.Common.Core.Interfaces;
using Module.Common.Core.Settings;
using Module.Common.Infrastructure.Persistence;
using Shared.Core;
using Shared.Core.Extensions;
using Shared.Models;

namespace Module.Common.Infrastructure.Services;

public class AzureBlobFileService : IFileService
{
    private readonly CommonDbContext _context;
    private readonly BlobServiceClient _blobServiceClient;
    private readonly AzureBlobSettings _settings;
    private readonly ILogger<AzureBlobFileService> _logger;

    public AzureBlobFileService(CommonDbContext context, IOptions<AzureBlobSettings> settings, ILogger<AzureBlobFileService> logger)
    {
        _context = context;
        _settings = settings.Value;
        _logger = logger;
        
        var connectionString = _settings.ConnectionString;
        if (string.IsNullOrEmpty(connectionString))
        {
            _logger.LogError("Azure Blob Storage connection string is not configured.");
            throw new CustomException("Azure Blob Storage connection string is not configured.");
        }
        
        _blobServiceClient = new BlobServiceClient(connectionString);
        _logger.LogInformation("AzureBlobFileService initialized successfully with container: {ContainerName}", _settings.ContainerName);
    }

    public async Task<FileStore> AddFileAsync(IFormFile file, FileType fileType, FileUse fileUse)
    {
        _logger.LogInformation("Starting file upload. FileName: {FileName}, FileType: {FileType}, FileUse: {FileUse}, Size: {FileSize} bytes", 
            file?.FileName, fileType, fileUse, file?.Length);

        if (file == null || file.Length == 0)
        {
            _logger.LogWarning("Invalid file provided - null or empty");
            throw new CustomException("Invalid file");
        }

        // Extract the file extension for validation
        var extension = Path.GetExtension(file.FileName);
        _logger.LogDebug("File extension: {Extension}", extension);

        // Validate file type
        if (!CommonFunctions.IsValidImageFile(extension))
        {
            _logger.LogWarning("Unsupported file type: {Extension}", extension);
            throw new CustomException("Unsupported file type. Only image files are allowed.");
        }

        // Generate unique filename
        var fileName = $"{Guid.NewGuid()}_{file.FileName}";
        _logger.LogDebug("Generated unique filename: {FileName}", fileName);
        
        try
        {
            // Get blob container client
            var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ContainerName);
            
            // Ensure container exists if configured to do so
            if (_settings.CreateContainerIfNotExists)
            {
                _logger.LogDebug("Creating container if not exists: {ContainerName}", _settings.ContainerName);
                await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);
            }
            else
            {
                // Ensure existing container has public access
                await EnsureContainerPublicAccess(containerClient);
            }

            // Get blob client
            var blobClient = containerClient.GetBlobClient(fileName);
            _logger.LogDebug("Blob client URI: {BlobUri}", blobClient.Uri);

            // Upload file to Azure Blob Storage
            using var stream = file.OpenReadStream();
            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = file.ContentType
                }
            };
            
            _logger.LogDebug("Uploading file to Azure Blob Storage with content type: {ContentType}", file.ContentType);
            await blobClient.UploadAsync(stream, uploadOptions);
            _logger.LogInformation("File uploaded successfully to Azure Blob Storage: {BlobUri}", blobClient.Uri);

            // Create FileStore record with blob URL
            var fileStore = new FileStore
            {
                FileName = fileName,
                FilePath = blobClient.Uri.ToString(), // Store the full blob URL
                FileType = fileType,
                FileUse = fileUse,
                CreatedAt = DateTimeExtensions.GetCurrentTimeIST()
            };

            await _context.FileStore.AddAsync(fileStore);
            await _context.SaveChangesAsync();
            _logger.LogInformation("File record saved to database with ID: {FileId}", fileStore.Id);

            return fileStore;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file {FileName} to Azure Blob Storage", fileName);
            throw;
        }
    }

    public async Task<bool> RemoveFileByIdAsync(int id)
    {
        _logger.LogInformation("Starting file deletion for ID: {FileId}", id);
        
        var file = await _context.FileStore.FindAsync(id);
        if (file == null)
        {
            _logger.LogWarning("File not found with ID: {FileId}", id);
            return false;
        }

        _logger.LogInformation("Found file to delete. FileName: {FileName}, FilePath: {FilePath}", file.FileName, file.FilePath);

        try
        {
            // Use the FileName directly as it contains the blob name
            var blobName = file.FileName;
            
            if (!string.IsNullOrEmpty(blobName))
            {
                var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ContainerName);
                var blobClient = containerClient.GetBlobClient(blobName);
                
                _logger.LogDebug("Blob client URI: {BlobUri}", blobClient.Uri);
                
                // Check if blob exists before attempting deletion
                var exists = await blobClient.ExistsAsync();
                _logger.LogDebug("Blob exists: {Exists}", exists.Value);
                
                if (exists.Value)
                {
                    // Delete blob from Azure Storage
                    var deleteResult = await blobClient.DeleteIfExistsAsync();
                    _logger.LogInformation("Blob deletion result: {DeleteResult} for blob: {BlobUri}", deleteResult.Value, blobClient.Uri);
                }
                else
                {
                    _logger.LogWarning("Blob does not exist in Azure Storage: {BlobUri}", blobClient.Uri);
                }
            }
            else
            {
                _logger.LogWarning("FileName is null or empty for file ID: {FileId}", id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting blob from Azure Storage for file ID: {FileId}, FileName: {FileName}", id, file.FileName);
            // Continue with database deletion even if blob deletion fails
        }

        try
        {
            // Remove from database
            _context.FileStore.Remove(file);
            await _context.SaveChangesAsync();
            _logger.LogInformation("File record removed from database for ID: {FileId}", id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing file record from database for ID: {FileId}", id);
            throw;
        }
    }

    public async Task<FileStore> GetFileByIdAsync(int id)
    {
        _logger.LogDebug("Retrieving file by ID: {FileId}", id);
        
        try
        {
            var file = await _context.FileStore.FindAsync(id);
            if (file == null)
            {
                _logger.LogWarning("File not found with ID: {FileId}", id);
            }
            else
            {
                _logger.LogDebug("File found: {FileName} for ID: {FileId}", file.FileName, id);
            }
            return file;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file by ID: {FileId}", id);
            throw;
        }
    }

    public async Task<IEnumerable<FileStore>> GetFilesByUseAsync(FileUse fileUse)
    {
        _logger.LogDebug("Retrieving files by use: {FileUse}", fileUse);
        
        try
        {
            var files = await _context.FileStore
                .Where(f => f.FileUse == fileUse)
                .ToListAsync();
            
            _logger.LogDebug("Found {Count} files for use: {FileUse}", files.Count, fileUse);
            return files;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving files by use: {FileUse}", fileUse);
            throw;
        }
    }

    private async Task EnsureContainerPublicAccess(BlobContainerClient containerClient)
    {
        try
        {
            _logger.LogDebug("Checking container public access for: {ContainerName}", _settings.ContainerName);
            var properties = await containerClient.GetPropertiesAsync();
            
            if (properties.Value.PublicAccess != PublicAccessType.Blob)
            {
                _logger.LogInformation("Setting container public access to Blob for: {ContainerName}", _settings.ContainerName);
                await containerClient.SetAccessPolicyAsync(PublicAccessType.Blob);
                _logger.LogInformation("Container public access updated successfully for: {ContainerName}", _settings.ContainerName);
            }
            else
            {
                _logger.LogDebug("Container already has correct public access: {ContainerName}", _settings.ContainerName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting container public access for: {ContainerName}", _settings.ContainerName);
            // Don't throw - this is not critical for the operation
        }
    }

    private string ExtractBlobNameFromUrl(string blobUrl)
    {
        try
        {
            _logger.LogDebug("Extracting blob name from URL: {BlobUrl}", blobUrl);
            var uri = new Uri(blobUrl);
            var segments = uri.Segments;
            
            _logger.LogDebug("URI segments: {Segments}", string.Join(", ", segments));
            _logger.LogDebug("Looking for container: {ContainerName}", _settings.ContainerName);
            
            // Find the container name segment and get everything after it
            var containerIndex = -1;
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                _logger.LogTrace("Checking segment: '{Segment}'", segment);
                
                if (segment.Equals($"{_settings.ContainerName}/", StringComparison.OrdinalIgnoreCase))
                {
                    containerIndex = i;
                    _logger.LogDebug("Found container at index: {ContainerIndex}", containerIndex);
                    break;
                }
            }
            
            if (containerIndex >= 0 && containerIndex < segments.Length - 1)
            {
                // Join all segments after the container name
                var blobName = string.Join("", segments.Skip(containerIndex + 1));
                _logger.LogDebug("Extracted blob name: {BlobName}", blobName);
                return blobName;
            }
            
            _logger.LogWarning("Could not find container '{ContainerName}' in URL segments", _settings.ContainerName);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting blob name from URL: {BlobUrl}", blobUrl);
            return null;
        }
    }
}
