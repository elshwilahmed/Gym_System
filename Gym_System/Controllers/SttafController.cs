using System.Security.Claims;
using Gym_Core.DTOs;
using Gym_Core.DTOs.SttafDTOs;
using Gym_Core.Interfaces;
using Gym_Core.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gym_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Receptionist")]
    public class StaffController : ControllerBase
    {
        private readonly IStaffPayrollService svc;
        public StaffController(IStaffPayrollService svc) => this.svc = svc;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ===== Check-in / Check-out: each user for themselves with current time (Admin + Receptionist) =====
        [HttpPost("MyCheckIn")]
        public async Task<ActionResult> MyCheckIn()
            => Ok(APIResponse<StaffAttendanceDto>.Success(await svc.CheckInAsync(CurrentUserId), "Checked in"));

        [HttpPost("MyCheckOut")]
        public async Task<ActionResult> MyCheckOut()
            => Ok(APIResponse<StaffAttendanceDto>.Success(await svc.CheckOutAsync(CurrentUserId), "Checked out"));

        // Today's status for the current employee (so frontend knows whether to show check-in or check-out button)
        [HttpGet("MyToday")]
        public async Task<ActionResult> MyToday()
            => Ok(APIResponse<StaffAttendanceDto?>.Success(await svc.GetTodayAsync(CurrentUserId)));

        // ===== Admin-only endpoints below =====
        [HttpGet("List")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> List()
            => Ok(APIResponse<List<StaffProfileDto>>.Success(await svc.GetStaffAsync()));

        [HttpGet("Profile/{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Profile(int userId)
            => Ok(APIResponse<StaffProfileDto>.Success(await svc.GetProfileAsync(userId)));

        [HttpPut("Profile/{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> UpdateProfile(int userId, UpdateStaffProfileDto dto)
            => Ok(APIResponse<StaffProfileDto>.Success(await svc.UpdateProfileAsync(userId, dto), "Settings updated"));

        // Admin records attendance for any trainer/staff (manual time)
        [HttpPut("Attendance/{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> SetAttendance(int userId, ManualAttendanceDto dto)
            => Ok(APIResponse<StaffAttendanceDto>.Success(await svc.SetAttendanceAsync(userId, dto, CurrentUserId)));

        [HttpDelete("Attendance/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> DeleteAttendance(int id)
        {
            await svc.DeleteAttendanceAsync(id);
            return Ok(APIResponse<string>.Success(null!, "Deleted"));
        }

        [HttpPost("Advance/{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> AddAdvance(int userId, AdvanceCreateDto dto)
            => Ok(APIResponse<AdvanceDto>.Success(await svc.AddAdvanceAsync(userId, dto, CurrentUserId)));

        [HttpDelete("Advance/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> DeleteAdvance(int id)
        {
            await svc.DeleteAdvanceAsync(id);
            return Ok(APIResponse<string>.Success(null!, "Deleted"));
        }

        [HttpGet("Payroll")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Payroll([FromQuery] int? year, [FromQuery] int? month)
        {
            var t = DateTime.UtcNow.Date;
            return Ok(APIResponse<List<PayrollSummaryDto>>
                .Success(await svc.GetMonthSummaryAsync(year ?? t.Year, month ?? t.Month)));
        }

        [HttpGet("Payroll/{userId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Detail(int userId, [FromQuery] int? year, [FromQuery] int? month)
        {
            var t = DateTime.UtcNow.Date;
            return Ok(APIResponse<PayrollDetailDto>
                .Success(await svc.GetDetailAsync(userId, year ?? t.Year, month ?? t.Month)));
        }

        [HttpPost("Payroll/{userId:int}/Adjustment")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> AddAdjustment(int userId, [FromQuery] int year, [FromQuery] int month, AdjustmentCreateDto dto)
            => Ok(APIResponse<PayrollDetailDto>.Success(await svc.AddAdjustmentAsync(userId, year, month, dto, CurrentUserId)));

        [HttpDelete("Payroll/Adjustment/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> DeleteAdjustment(int id)
            => Ok(APIResponse<PayrollDetailDto>.Success(await svc.DeleteAdjustmentAsync(id)));

        [HttpPut("Payroll/{userId:int}/NetOverride")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> NetOverride(int userId, [FromQuery] int year, [FromQuery] int month, NetOverrideDto dto)
            => Ok(APIResponse<PayrollDetailDto>.Success(await svc.SetNetOverrideAsync(userId, year, month, dto)));

        [HttpPost("Payroll/{userId:int}/Recalculate")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Recalculate(int userId, [FromQuery] int year, [FromQuery] int month)
            => Ok(APIResponse<PayrollDetailDto>.Success(await svc.RecalculateAsync(userId, year, month), "Recalculated"));

        [HttpPost("Payroll/{userId:int}/Pay")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Pay(int userId, [FromQuery] int year, [FromQuery] int month)
            => Ok(APIResponse<PayrollDetailDto>.Success(await svc.PayAsync(userId, year, month, CurrentUserId), "Salary paid"));
    }
}