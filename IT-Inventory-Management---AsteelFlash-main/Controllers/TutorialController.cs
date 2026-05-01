using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITStockM.Controllers
{
    [ApiController]
    [Route("api/tutorial")]
    [Authorize]
    public class TutorialController : ControllerBase
    {
        private readonly ITStockManagmentService _service;

        public TutorialController(ITStockManagmentService service)
        {
            _service = service;
        }

        // GET /api/tutorial/status?employeeId=5
        [HttpGet("status")]
        public async Task<IActionResult> GetStatus([FromQuery] int employeeId)
        {
            var completed = await _service.GetTutorialCompleted(employeeId);
            return Ok(new { completed });
        }

        // POST /api/tutorial/complete
        [HttpPost("complete")]
        public async Task<IActionResult> MarkComplete([FromBody] TutorialCompleteRequest req)
        {
            await _service.SetTutorialCompleted(req.EmployeeId);
            return Ok(new { success = true });
        }

        public class TutorialCompleteRequest
        {
            public int EmployeeId { get; set; }
        }
    }
}
