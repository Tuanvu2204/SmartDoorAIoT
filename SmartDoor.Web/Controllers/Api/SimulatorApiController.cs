using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartDoor.Web.Models;
using SmartDoor.Web.Services;

namespace SmartDoor.Web.Controllers.Api;

[ApiController]
[Route("api/simulator")]
[Authorize(Policy = "AdminOnly")]
public class SimulatorApiController : ControllerBase
{
    private readonly AccessService _accessService;
    private readonly IConfiguration _config;

    public SimulatorApiController(AccessService accessService, IConfiguration config)
    {
        _accessService = accessService;
        _config = config;
    }

    [HttpPost("scan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Scan([FromBody] SimulateScanRequest req)
    {
        if (!_config.GetValue("SmartDoor:DemoMode", false))
        {
            return StatusCode(403, new { error = "Chế độ mô phỏng đang tắt." });
        }

        var result = await _accessService.EvaluateAndLogAsync(new AccessCheckRequest
        {
            DoorId = req.DoorId,
            CardUid = req.CardUid,
            RequestId = req.RequestId,
            Source = AccessSource.Simulator,
            AuthMethod = AuthMethods.Rfid
        });

        if (result.IsValidationError)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }
        if (result.IsConflict)
        {
            return Conflict(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    [HttpPost("pin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pin([FromBody] SimulatePinRequest req)
    {
        if (!_config.GetValue("SmartDoor:DemoMode", false))
        {
            return StatusCode(403, new { error = "Chế độ mô phỏng đang tắt." });
        }

        var result = await _accessService.EvaluatePinAndLogAsync(
            req.DoorId,
            deviceId: null,
            req.UserId,
            req.Pin,
            req.RequestId,
            AccessSource.Simulator);

        if (result.IsValidationError)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }
        if (result.IsConflict)
        {
            return Conflict(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }
}

