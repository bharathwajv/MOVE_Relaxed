using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Module.Common.Core.Entities;
using Module.Common.Core.Enums;
using Module.Common.Core.Interfaces;
using Module.Common.Infrastructure.Persistence;
using Shared.Core;
using Shared.Core.Extensions;
using Shared.Models;

namespace Module.Common.Infrastructure.Services;

public class LocalFileService : IFileService
{
    private readonly CommonDbContext _context;
    private readonly string _uploadPath;

    public LocalFileService(CommonDbContext context)
    {
        _context = context;
        _uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");

        if (!Directory.Exists(_uploadPath)) Directory.CreateDirectory(_uploadPath);
    }

    public async Task<FileStore> AddFileAsync(IFormFile file, FileType fileType, FileUse fileUse)
    {
        if (file == null || file.Length == 0)
            throw new CustomException("Invalid file");
        // extract the file extension for some specific purpose - like validation
        var extension = Path.GetExtension(file.FileName);

        // You can add validation here to allow only specific files using the extension extracted - 
        if (!CommonFunctions.IsValidImageFile(extension))
            throw new CustomException("Unsupported file type. Only image files are allowed.");
        var fileName = $"{Guid.NewGuid()}_{file.FileName}";
        var physicalPath = Path.Combine(_uploadPath, fileName); // where to actually save
        var relativePath = Path.Combine("/uploads", fileName).Replace("\\", "/"); // stored in DB and served via URL

        using (var stream = new FileStream(physicalPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var fileStore = new FileStore
        {
            FileName = fileName,
            FilePath = relativePath, // <- changed here
            FileType = fileType,
            FileUse = fileUse,
            CreatedAt = DateTimeExtensions.GetCurrentTimeIST()
        };

        await _context.FileStore.AddAsync(fileStore);
        await _context.SaveChangesAsync();

        return fileStore;
    }

    public async Task<bool> RemoveFileByIdAsync(int id)
    {
        var file = await _context.FileStore.FindAsync(id);
        if (file == null)
            return false;

        if (File.Exists(file.FilePath)) File.Delete(file.FilePath);

        _context.FileStore.Remove(file);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<FileStore> GetFileByIdAsync(int id)
    {
        return await _context.FileStore.FindAsync(id);
    }

    public async Task<IEnumerable<FileStore>> GetFilesByUseAsync(FileUse fileUse)
    {
        return await _context.FileStore
            .Where(f => f.FileUse == fileUse)
            .ToListAsync();
    }
}