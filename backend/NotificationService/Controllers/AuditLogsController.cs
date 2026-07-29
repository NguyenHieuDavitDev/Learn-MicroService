using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Services;
using Shared.Auth;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.AdminOrTeacher)]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogQueryService _auditLogs;

    public AuditLogsController(IAuditLogQueryService auditLogs) => _auditLogs = auditLogs;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int limit = 50) =>
        Ok(await _auditLogs.GetRecentAsync(limit));
}
