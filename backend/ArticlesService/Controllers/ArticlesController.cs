using ArticlesService.Dto;
using ArticlesService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace ArticlesService.Controllers;

[ApiController]
[Route("api/articles")]
[Authorize]
public class ArticlesController(IArticleAppService articles) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? authorId,
        [FromQuery] byte? category,
        [FromQuery] byte? status)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            // Non-admin: published for everyone, or own drafts
            var list = await articles.GetAllAsync(authorId, category, status);
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            return Ok(list.Where(x =>
                x.Status == 2 || x.AuthorId == me).ToList());
        }

        return Ok(await articles.GetAllAsync(authorId, category, status));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<ArticleDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? authorId = null,
        [FromQuery] byte? category = null,
        [FromQuery] byte? status = null,
        [FromQuery] bool? isFeatured = null)
    {
        var result = await articles.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            authorId, category, status, isFeatured);

        if (User.IsInRole(AppRoles.Admin)) return Ok(result);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        var filtered = result.Items.Where(x => x.Status == 2 || x.AuthorId == me).ToList();
        return Ok(new PagedResultDto<ArticleDto>(
            filtered, result.Page, result.PageSize, filtered.Count,
            filtered.Count == 0 ? 0 : 1));
    }

    [HttpGet("slug/{slug}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var (result, error) = await articles.GetBySlugAsync(slug);
        if (error is not null) return NotFound(new { message = error });
        if (!User.IsInRole(AppRoles.Admin)
            && result!.Status != 2
            && !User.CanManageStaff(result.AuthorId))
            return Forbid();
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await articles.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.IsInRole(AppRoles.Admin)
            && result!.Status != 2
            && !User.CanManageStaff(result.AuthorId))
            return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateArticleDto dto)
    {
        if (!User.CanManageStaff(dto.AuthorId)) return Forbid();
        var (result, error) = await articles.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateArticleDto dto)
    {
        var (existing, findError) = await articles.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.AuthorId) || !User.CanManageStaff(dto.AuthorId))
            return Forbid();

        var (result, error) = await articles.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await articles.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.AuthorId)) return Forbid();

        var (success, error) = await articles.DeleteAsync(id);
        if (!success) return BadRequest(new { message = error });
        return NoContent();
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? authorId = null,
        [FromQuery] byte? category = null,
        [FromQuery] byte? status = null,
        [FromQuery] bool? isFeatured = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await articles.ExportAsync(q, tabular, authorId, category, status, isFeatured);
            return TabularFileResult.File(bytes, tabular, "articles");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("import-template")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ImportTemplate([FromQuery] string format = "xlsx")
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await articles.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "articles-template");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("import")]
    [Authorize(Roles = AppRoles.Admin)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<ImportResult>> Import(IFormFile file, [FromQuery] string? format = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Chưa chọn file import" });

        try
        {
            var tabular = ResolveFormat(file.FileName, format);
            await using var stream = file.OpenReadStream();
            var result = await articles.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static TabularFormat ResolveFormat(string fileName, string? format)
    {
        if (!string.IsNullOrWhiteSpace(format))
            return TabularFormatParser.Parse(format);

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".csv" => TabularFormat.Csv,
            ".xlsx" => TabularFormat.Xlsx,
            _ => throw new ArgumentException("File phải là .csv hoặc .xlsx"),
        };
    }
}
