using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.Common.Core.Enums;
using Module.Common.Core.Interfaces;
using Shared.Core;

namespace Module.Common.Controllers;

[ApiController]
[Route("api/game/[controller]")]
public class FileController(IFileService fileService) : ControllerBase

{
    [AdminOnly]
    [HttpPost("files")]
    public async Task<ActionResult<object>> AddFile(IFormFile file, FileType fileType, FileUse fileUse)
    {
        var result = await fileService.AddFileAsync(file, fileType, fileUse);
        return Ok(result);
    }

    [AdminOnly]
    [HttpDelete("files/{id}")]
    public async Task<ActionResult> RemoveFile(int id)
    {
        var result = await fileService.RemoveFileByIdAsync(id);
        if (!result)
            return NotFound();
        return Ok();
    }

    [UserOrAdmin]
    [HttpGet("files/{id}")]
    public async Task<ActionResult<object>> GetFile(int id)
    {
        var file = await fileService.GetFileByIdAsync(id);
        if (file == null)
            return NotFound();
        return Ok(file);
    }

    [UserOrAdmin]
    [HttpGet("files/use/{fileUse}")]
    public async Task<ActionResult<object>> GetFilesByUse(FileUse fileUse)
    {
        var files = await fileService.GetFilesByUseAsync(fileUse);
        return Ok(files);
    }
}