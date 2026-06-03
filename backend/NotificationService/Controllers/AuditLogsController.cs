using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditLogsController : ControllerBase
{
    private readonly NotificationDbContext _db;

    public AuditLogsController(NotificationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int limit = 50)
    {
        var logs = await _db.AuditLogs
            .OrderByDescending(l => l.OccurredAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(l => new
            {
                l.Id,
                l.EventType,
                l.StudentId,
                l.StudentCode,
                l.FullName,
                l.Message,
                l.OccurredAt,
                l.CreatedAt
            })
            .ToListAsync();

        return Ok(logs);
    }
}
