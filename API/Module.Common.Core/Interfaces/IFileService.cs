using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Module.Common.Core.Entities;
using Module.Common.Core.Enums;

namespace Module.Common.Core.Interfaces;

public interface IFileService
{
    Task<FileStore> AddFileAsync(IFormFile file, FileType fileType, FileUse fileUse);
    Task<bool> RemoveFileByIdAsync(int id);
    Task<FileStore> GetFileByIdAsync(int id);
    Task<IEnumerable<FileStore>> GetFilesByUseAsync(FileUse fileUse);
}