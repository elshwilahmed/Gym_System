using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.DTOs.SttafDTOs;

namespace Gym_Core.Interfaces
{
    public interface IStaffPayrollService
    {
        Task<List<StaffProfileDto>> GetStaffAsync();
        Task<StaffProfileDto> GetProfileAsync(int userId);
        Task<StaffProfileDto> UpdateProfileAsync(int userId, UpdateStaffProfileDto dto);

        Task<StaffAttendanceDto> CheckInAsync(int userId);
        Task<StaffAttendanceDto> CheckOutAsync(int userId);
        Task<StaffAttendanceDto?> GetTodayAsync(int userId);
        Task<StaffAttendanceDto> SetAttendanceAsync(int userId, ManualAttendanceDto dto, int adminId);
        Task DeleteAttendanceAsync(int attendanceId);

        Task<AdvanceDto> AddAdvanceAsync(int userId, AdvanceCreateDto dto, int adminId);
        Task DeleteAdvanceAsync(int advanceId);

        Task<List<PayrollSummaryDto>> GetMonthSummaryAsync(int year, int month);
        Task<PayrollDetailDto> GetDetailAsync(int userId, int year, int month);

        Task<PayrollDetailDto> AddAdjustmentAsync(int userId, int year, int month, AdjustmentCreateDto dto, int adminId);
        Task<PayrollDetailDto> DeleteAdjustmentAsync(int adjustmentId);
        Task<PayrollDetailDto> SetNetOverrideAsync(int userId, int year, int month, NetOverrideDto dto);
        Task<PayrollDetailDto> RecalculateAsync(int userId, int year, int month);
        Task<PayrollDetailDto> PayAsync(int userId, int year, int month, int adminId);
    }
}

