using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Gym_Core.DTOs.SttafDTOs;
using Gym_Core.Enums;
using Gym_Core.Exceptions;

using Gym_Core.Interfaces;
using Gym_Core.Models;
using Gym_Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Gym_Infrastructure.Services
{
    public class StaffPayrollService : IStaffPayrollService
    {
        private readonly GymDbContext db;
        private readonly UserManager<AppUser> userManager;

        public StaffPayrollService(GymDbContext db, UserManager<AppUser> userManager)
        {
            this.db = db;
            this.userManager = userManager;
        }

        // ===============helpers===================
        private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

        private static WorkDays ToFlag(DayOfWeek d) => d switch
        {
            DayOfWeek.Saturday => WorkDays.Saturday,
            DayOfWeek.Sunday => WorkDays.Sunday,
            DayOfWeek.Monday => WorkDays.Monday,
            DayOfWeek.Tuesday => WorkDays.Tuesday,
            DayOfWeek.Wednesday => WorkDays.Wednesday,
            DayOfWeek.Thursday => WorkDays.Thursday,
            _ => WorkDays.Friday
        };

        private static WorkDays ParseDays(IEnumerable<string> names)
        {
            var result = WorkDays.None;
            foreach (var n in names)
            {
                if (!Enum.TryParse<WorkDays>(n, true, out var f) || f == WorkDays.None)
                    throw new BadRequestException($"Invalid day: {n}");
                result |= f;
            }
            return result;
        }

        private static List<string> DaysToList(WorkDays w) =>
            Enum.GetValues<WorkDays>().Where(d => d != WorkDays.None && w.HasFlag(d)).Select(d => d.ToString()).ToList();

        private static (DateTime from, DateTime to) MonthRange(int year, int month)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
                throw new BadRequestException("Invalid year/month.");
            var from = new DateTime(year, month, 1);
            return (from, from.AddMonths(1));      // exclusive to
        }

        private static IEnumerable<DateTime> WorkingDays(int year, int month, WorkDays wd)
        {
            var (from, to) = MonthRange(year, month);
            for (var d = from; d < to; d = d.AddDays(1))
                if (wd.HasFlag(ToFlag(d.DayOfWeek))) yield return d;
        }

        private async Task<AppUser> GetUserAsync(int userId) =>
            await userManager.FindByIdAsync(userId.ToString())
                ?? throw new NotFoundException("Employee not found.");

        private async Task<StaffProfile> GetOrCreateProfileEntityAsync(int userId)
        {
            var user = await GetUserAsync(userId);
            if (await userManager.IsInRoleAsync(user, "Admin"))                   // no sttaf profile for admins
                throw new BadRequestException("Admin accounts do not have a staff payroll profile.");

            var p = await db.StaffProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
            if (p != null) return p;

            p = new StaffProfile { UserId = userId, UpdatedAt = DateTime.UtcNow };
            db.StaffProfiles.Add(p);
            await db.SaveChangesAsync();
            return p;
        }

        private static StaffProfileDto MapProfile(AppUser u, StaffProfile p) => new()
        {
            UserId = u.Id,
            FullName = u.FirstName + " " + u.LastName,
            IsActive = u.IsActive,
            BaseSalary = p.BaseSalary,
            RequiredHoursPerDay = p.RequiredHoursPerDay,
            WorkDays = DaysToList(p.WorkDays),
            IsPayrollActive = p.IsPayrollActive
        };

        // =================settings=======================
        public async Task<List<StaffProfileDto>> GetStaffAsync()
        {
            int adminRoleId = (int)EmployeeRole.Admin;   // 1

            var adminUserIds = adminRoleId == 0         // defult if no role = admin
                                ? new List<int>()
                                : await db.UserRoles
                                          .Where(ur => ur.RoleId == adminRoleId)
                                          .Select(ur => ur.UserId)
                                          .ToListAsync();

            var users = await userManager.Users.Where(u => !adminUserIds.Contains(u.Id)).OrderBy(u => u.Id).ToListAsync();
            var profiles = await db.StaffProfiles.ToListAsync();
            return users.Select(u =>
                MapProfile(u, profiles.FirstOrDefault(p => p.UserId == u.Id)
                              ?? new StaffProfile { UserId = u.Id })).ToList();
        }

        public async Task<StaffProfileDto> GetProfileAsync(int userId)
        {
            var u = await GetUserAsync(userId);
            return MapProfile(u, await GetOrCreateProfileEntityAsync(userId));
        }

        public async Task<StaffProfileDto> UpdateProfileAsync(int userId, UpdateStaffProfileDto dto)  // paid => snapshot
        {
            var u = await GetUserAsync(userId);
            var p = await GetOrCreateProfileEntityAsync(userId);

            if (dto.BaseSalary.HasValue)
                p.BaseSalary = dto.BaseSalary.Value;

            if (dto.RequiredHoursPerDay.HasValue)
                p.RequiredHoursPerDay = dto.RequiredHoursPerDay.Value;

            if (dto.WorkDays is { Count: > 0 })
                p.WorkDays = ParseDays(dto.WorkDays);

            if (dto.IsPayrollActive.HasValue)
                p.IsPayrollActive = dto.IsPayrollActive.Value;
            p.UpdatedAt = DateTime.UtcNow;

            await db.SaveChangesAsync();
            return MapProfile(u, p);
        }

        // =================check in & out================
        private async Task EnsureMonthNotPaidAsync(int userId, DateTime date)
        {
            var paid = await db.PayrollRuns.AnyAsync(r =>
                r.UserId == userId && r.Year == date.Year && r.Month == date.Month && r.Status == PayrollStatus.Paid);
            if (paid) throw new BadRequestException("This month is already paid and locked.");
        }

        private static StaffAttendanceDto MapAttendance(StaffAttendance a, decimal required)
        {
            decimal? hours = a.CheckOut.HasValue ? Round((decimal)(a.CheckOut.Value - a.CheckIn).TotalHours) : null;
            decimal? diff = hours.HasValue
                    ? Round(hours.Value - required)
                    : null; return new StaffAttendanceDto
                    {
                        Id = a.Id,
                        WorkDate = a.WorkDate,
                        CheckIn = a.CheckIn,
                        CheckOut = a.CheckOut,
                        Hours = hours,
                        RequiredHours = required,
                        Diff = diff,
                        Status = a.Status.ToString(),
                        IsManual = a.IsManual,
                        Note = a.Note
                    };
        }

        public async Task<StaffAttendanceDto> CheckInAsync(int userId)
        {
            var user = await GetUserAsync(userId);
            if (!user.IsActive) throw new BadRequestException("This employee is disabled.");

            var p = await GetOrCreateProfileEntityAsync(userId);
            var today = DateTime.UtcNow.Date;
            await EnsureMonthNotPaidAsync(userId, today);

            var existing = await db.StaffAttendances
              .FirstOrDefaultAsync(a => a.UserId == userId && a.WorkDate == DateOnly.FromDateTime(today));
            if (existing != null)
                throw new ConflictException("Already checked in today.");

            var rec = new StaffAttendance
            {
                UserId = userId,
                WorkDate = DateOnly.FromDateTime(today),
                CheckIn = DateTime.UtcNow,
                Status = AttendanceStatus.MissingCheckOut
            };
            db.StaffAttendances.Add(rec);
            await db.SaveChangesAsync();
            return MapAttendance(rec, p.RequiredHoursPerDay);
        }

        public async Task<StaffAttendanceDto> CheckOutAsync(int userId)
        {
            var p = await GetOrCreateProfileEntityAsync(userId);
            var today = DateTime.UtcNow.Date;
            await EnsureMonthNotPaidAsync(userId, today);

            var rec = await db.StaffAttendances
                .FirstOrDefaultAsync(a => a.UserId == userId && a.WorkDate == DateOnly.FromDateTime(today))
                      ?? throw new BadRequestException("No check-in found for today.");
            if (rec.CheckOut != null) throw new ConflictException("Already checked out.");

            rec.CheckOut = DateTime.UtcNow;
            rec.Status = AttendanceStatus.Present;
            await db.SaveChangesAsync();
            return MapAttendance(rec, p.RequiredHoursPerDay);
        }

        public async Task<StaffAttendanceDto?> GetTodayAsync(int userId)
        {
            var p = await GetOrCreateProfileEntityAsync(userId);
            var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

            var rec = await db.StaffAttendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.WorkDate == today);

            return rec == null ? null : MapAttendance(rec, p.RequiredHoursPerDay);
        }
        // Manual entry/edit by admin (handles absence and missing check-out)
        public async Task<StaffAttendanceDto> SetAttendanceAsync(int userId, ManualAttendanceDto dto, int adminId)
        {
            var p = await GetOrCreateProfileEntityAsync(userId);
            var day = dto.WorkDate.Date;
            await EnsureMonthNotPaidAsync(userId, day);

            if (dto.CheckIn.HasValue)
            {
                if (dto.CheckIn.Value.Date != day)
                    throw new BadRequestException("Check-in time does not belong to this day.");
            }

            var checkOut = dto.CheckOut;
            if (checkOut.HasValue)
            {
                if (!dto.CheckIn.HasValue)
                    throw new BadRequestException("Check-in time must be entered first when specifying check-out time.");

                if (checkOut.Value == dto.CheckIn.Value)
                    throw new BadRequestException("Check-out time is equal to check-in time.");

                if (checkOut.Value < dto.CheckIn.Value)
                    checkOut = checkOut.Value.AddDays(1);

                if ((checkOut.Value - dto.CheckIn.Value).TotalHours > 24)
                    throw new BadRequestException("Shift cannot exceed 24 hours.");
            }

            var rec = await db.StaffAttendances
                .FirstOrDefaultAsync(a => a.UserId == userId && a.WorkDate == DateOnly.FromDateTime(day));

            if (rec == null)
            {
                if (!dto.CheckIn.HasValue)
                    throw new BadRequestException("Check-in is required when creating a new attendance record.");

                rec = new StaffAttendance
                {
                    UserId = userId,
                    WorkDate = DateOnly.FromDateTime(day),
                    CheckIn = dto.CheckIn.Value
                };
                db.StaffAttendances.Add(rec);
            }
            else if (dto.CheckIn.HasValue)
            {
                rec.CheckIn = dto.CheckIn.Value;
            }

            if (checkOut.HasValue)
                rec.CheckOut = checkOut.Value;



            rec.Status = rec.CheckOut.HasValue ? AttendanceStatus.Present : AttendanceStatus.MissingCheckOut;
            rec.IsManual = true;
            if (dto.Note != null)
                rec.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            rec.EditedByUserId = adminId;

            await db.SaveChangesAsync();
            return MapAttendance(rec, p.RequiredHoursPerDay);
        }
        public async Task DeleteAttendanceAsync(int attendanceId)
        {
            var rec = await db.StaffAttendances.FindAsync(attendanceId)
                      ?? throw new NotFoundException("Attendance not found.");

            await EnsureMonthNotPaidAsync(rec.UserId, rec.WorkDate.ToDateTime(TimeOnly.MinValue));
            db.StaffAttendances.Remove(rec);

            await db.SaveChangesAsync();
        }

        // =================Advanse=================
        public async Task<AdvanceDto> AddAdvanceAsync(int userId, AdvanceCreateDto dto, int adminId)
        {
            await GetUserAsync(userId);
            await EnsureMonthNotPaidAsync(userId, dto.Date.Date);

            var a = new StaffAdvance
            {
                UserId = userId,
                Date = DateOnly.FromDateTime(dto.Date),
                Amount = dto.Amount,
                Note = dto.Note?.Trim(),
                CreatedByUserId = adminId
            };
            db.StaffAdvances.Add(a);
            await db.SaveChangesAsync();
            return new AdvanceDto
            {
                Id = a.Id,
                Date = a.Date.ToDateTime(TimeOnly.MinValue),
                Amount = a.Amount,
                Note = a.Note
            };
        }

        public async Task DeleteAdvanceAsync(int advanceId)
        {
            var a = await db.StaffAdvances.FindAsync(advanceId) ?? throw new NotFoundException("Advance not found.");
            await EnsureMonthNotPaidAsync(a.UserId, a.Date.ToDateTime(TimeOnly.MinValue));

            db.StaffAdvances.Remove(a);
            await db.SaveChangesAsync();
        }

        // ================= Calculation =================
        private class Calc
        {
            public int WorkingDays, DaysPresent, DaysAbsent, MissingCheckOut;
            public decimal Required, Actual, Diff, Rate, HoursAmount, Advances, AutoNet;
            public List<StaffAttendanceDto> Days = new();
            public List<AdvanceDto> AdvanceList = new();
        }

        private async Task<Calc> CalculateAsync(StaffProfile p, int year, int month) // salary calculating
        {
            var (from, to) = MonthRange(year, month);
            var fromDate = DateOnly.FromDateTime(from);
            var toDate = DateOnly.FromDateTime(to);

            var workDays = WorkingDays(year, month, p.WorkDays)
                .Select(d => DateOnly.FromDateTime(d))
                .ToList();

            var records = await db.StaffAttendances
                .Where(a => a.UserId == p.UserId && a.WorkDate >= fromDate && a.WorkDate < toDate)
                .ToListAsync();

            var advances = (await db.StaffAdvances
                .Where(a => a.UserId == p.UserId && a.Date >= fromDate && a.Date < toDate)
                .ToListAsync())
                .OrderBy(a => a.Date)
                .ToList();

            var c = new Calc
            {
                WorkingDays = workDays.Count,
                Required = Round(workDays.Count * p.RequiredHoursPerDay)
            };
            c.Rate = c.Required > 0 ? p.BaseSalary / c.Required : 0;

            var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
            decimal actual = 0, countedTotal = 0, requiredSoFar = 0;

            foreach (var day in workDays)
            {
                var rec = records.FirstOrDefault(r => r.WorkDate == day);
                if (rec == null)
                {
                    if (day < today)                       // actual absence only for past days
                    {
                        c.DaysAbsent++;
                        requiredSoFar += p.RequiredHoursPerDay;
                    }
                    continue;
                }

                requiredSoFar += p.RequiredHoursPerDay;

                if (rec.CheckOut == null)
                {
                    c.MissingCheckOut++;
                    c.Days.Add(MapAttendance(rec, p.RequiredHoursPerDay));
                    continue;
                }

                c.DaysPresent++;
                var hrs = (decimal)(rec.CheckOut.Value - rec.CheckIn).TotalHours;
                actual += hrs;
                countedTotal += Math.Min(hrs, p.RequiredHoursPerDay);
                c.Days.Add(MapAttendance(rec, p.RequiredHoursPerDay));
            }

            c.Actual = Round(actual);
            var payableDiff = Round(countedTotal - requiredSoFar);
            c.Diff = payableDiff;                                   // less than or equal zero always (no over time)
            c.HoursAmount = Round(payableDiff * c.Rate);

            c.Advances = advances.Sum(a => a.Amount);
            c.AdvanceList = advances
                .Select(a => new AdvanceDto
                {
                    Id = a.Id,
                    Date = a.Date.ToDateTime(TimeOnly.MinValue),
                    Amount = a.Amount,
                    Note = a.Note
                })
                .ToList();

            c.AutoNet = Round(p.BaseSalary + c.HoursAmount - c.Advances);  // base + (0 or - for absent) - advance
            c.Days = c.Days.OrderBy(d => d.WorkDate).ToList();

            return c;
        }
        private static decimal ComputeFinal(decimal autoNet, decimal adjustments, decimal? overrideNet) =>
            overrideNet ?? Round(autoNet + adjustments);

        private static decimal AdjTotal(IEnumerable<PayrollAdjustment> adj) =>
            adj.Sum(a => a.Type == AdjustmentType.Bonus ? a.Amount : -a.Amount);

        // Monthly statement: Draft updates, Paid is locked
        private async Task<PayrollRun> GetOrCreateRunAsync(int userId, int year, int month, bool refreshDraft)
        {
            var run = await db.PayrollRuns.Include(r => r.Adjustments)
                .FirstOrDefaultAsync(r => r.UserId == userId && r.Year == year && r.Month == month);

            if (run != null && run.Status == PayrollStatus.Paid) return run;

            var profile = await GetOrCreateProfileEntityAsync(userId);
            if (run == null)
            {
                run = new PayrollRun { UserId = userId, Year = year, Month = month, Status = PayrollStatus.Draft };
                db.PayrollRuns.Add(run);
                refreshDraft = true;
            }
            if (refreshDraft) await FillSnapshotAsync(run, profile);
            return run;
        }

        private async Task FillSnapshotAsync(PayrollRun run, StaffProfile p)
        {
            var c = await CalculateAsync(p, run.Year, run.Month);
            run.BaseSalary = p.BaseSalary;
            run.RequiredHoursPerDay = p.RequiredHoursPerDay;
            run.WorkingDaysInMonth = c.WorkingDays;
            run.DaysPresent = c.DaysPresent;
            run.DaysAbsent = c.DaysAbsent;
            run.RequiredHours = c.Required;
            run.ActualHours = c.Actual;
            run.HoursDiff = c.Diff;
            run.HourlyRate = Round(c.Rate);
            run.HoursAmount = c.HoursAmount;
            run.AdvancesTotal = c.Advances;
            run.AutoNet = c.AutoNet;
            run.AdjustmentsTotal = AdjTotal(run.Adjustments);
            run.FinalNet = ComputeFinal(run.AutoNet, run.AdjustmentsTotal, run.NetOverride);
        }

        private async Task<PayrollDetailDto> BuildDetailAsync(PayrollRun run, AppUser user)
        {
            var profile = await GetOrCreateProfileEntityAsync(run.UserId);
            var isPaid = run.Status == PayrollStatus.Paid;
            var c = await CalculateAsync(profile, run.Year, run.Month);   // day and advance details (for display)

            return new PayrollDetailDto
            {
                UserId = run.UserId,
                FullName = user.FirstName + " " + user.LastName,
                Year = run.Year,
                Month = run.Month,
                Status = run.Status.ToString(),
                BaseSalary = run.BaseSalary,
                HoursDiff = run.HoursDiff,
                AdvancesTotal = run.AdvancesTotal,
                AutoNet = run.AutoNet,
                FinalNet = run.FinalNet,
                HasManualChange = run.NetOverride != null || run.Adjustments.Any(),
                MissingCheckOutDays = c.MissingCheckOut,
                WorkingDaysInMonth = run.WorkingDaysInMonth,
                DaysPresent = run.DaysPresent,
                DaysAbsent = run.DaysAbsent,
                RequiredHours = run.RequiredHours,
                ActualHours = run.ActualHours,
                HourlyRate = run.HourlyRate,
                HoursAmount = run.HoursAmount,
                AdjustmentsTotal = run.AdjustmentsTotal,
                NetOverride = run.NetOverride,
                OverrideReason = run.OverrideReason,
                PaidAt = run.PaidAt,
                Days = c.Days,
                Advances = c.AdvanceList,
                IsSnapshot = isPaid,
                Adjustments = run.Adjustments.OrderBy(a => a.CreatedAt).Select(a => new AdjustmentDto
                {
                    Id = a.Id,
                    Type = a.Type.ToString(),
                    Amount = a.Amount,
                    Reason = a.Reason,
                    CreatedAt = a.CreatedAt
                }).ToList()
            };
        }

        public async Task<List<PayrollSummaryDto>> GetMonthSummaryAsync(int year, int month)
        {
            MonthRange(year, month);
            int adminRoleId = (int)EmployeeRole.Admin;
            var adminUserIds = adminRoleId == 0 ? new List<int>() :
                await db.UserRoles
                          .Where(ur => ur.RoleId == adminRoleId)
                          .Select(ur => ur.UserId)
                          .ToListAsync();

            var users = await userManager.Users
                .Where(u => !adminUserIds.Contains(u.Id))
                .OrderBy(u => u.Id)
                .ToListAsync(); var list = new List<PayrollSummaryDto>();

            foreach (var u in users)
            {
                var profile = await db.StaffProfiles.FirstOrDefaultAsync(p => p.UserId == u.Id);
                var existingRun = await db.PayrollRuns.Include(r => r.Adjustments)
                    .FirstOrDefaultAsync(r => r.UserId == u.Id && r.Year == year && r.Month == month);

                if (profile == null && existingRun == null) continue;           // no settings and no run
                if (existingRun == null && profile is { IsPayrollActive: false }) continue;

                PayrollRun run;
                if (existingRun is { Status: PayrollStatus.Paid }) run = existingRun;
                else
                {
                    var activeProfile = profile ?? await GetOrCreateProfileEntityAsync(u.Id);
                    run = existingRun ?? new PayrollRun
                    {
                        UserId = u.Id,
                        Year = year,
                        Month = month,
                        Status = PayrollStatus.Draft
                    };
                    await FillSnapshotAsync(run, activeProfile);
                }

                var missing = existingRun is { Status: PayrollStatus.Paid } ? 0
                    : (await CalculateAsync(profile ?? new StaffProfile { UserId = u.Id }, year, month)).MissingCheckOut;

                list.Add(new PayrollSummaryDto
                {
                    UserId = u.Id,
                    FullName = u.FirstName + " " + u.LastName,
                    Year = year,
                    Month = month,
                    Status = run.Status.ToString(),
                    BaseSalary = run.BaseSalary,
                    HoursDiff = run.HoursDiff,
                    AdvancesTotal = run.AdvancesTotal,
                    AutoNet = run.AutoNet,
                    FinalNet = run.FinalNet,
                    HasManualChange = run.NetOverride != null || run.Adjustments.Any(),
                    MissingCheckOutDays = missing
                });
            }
            return list;
        }

        public async Task<PayrollDetailDto> GetDetailAsync(int userId, int year, int month)
        {
            MonthRange(year, month);
            var user = await GetUserAsync(userId);
            var run = await GetOrCreateRunAsync(userId, year, month, refreshDraft: true);
            await db.SaveChangesAsync();
            return await BuildDetailAsync(run, user);
        }

        // ================= Manual Adjustment =================
        private void EnsureDraft(PayrollRun run)
        {
            if (run.Status == PayrollStatus.Paid)
                throw new BadRequestException("This payroll is paid and locked. Recalculate is not allowed.");
        }

        public async Task<PayrollDetailDto> AddAdjustmentAsync(int userId, int year, int month, AdjustmentCreateDto dto, int adminId)
        {
            var user = await GetUserAsync(userId);
            var run = await GetOrCreateRunAsync(userId, year, month, refreshDraft: true);
            EnsureDraft(run);

            var adj = new PayrollAdjustment
            {
                Type = dto.Type,
                Amount = dto.Amount,
                Reason = dto.Reason.Trim(),
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = adminId
            };
            run.Adjustments.Add(adj);
            await db.SaveChangesAsync();

            run.AdjustmentsTotal = AdjTotal(run.Adjustments);
            run.FinalNet = ComputeFinal(run.AutoNet, run.AdjustmentsTotal, run.NetOverride);
            await db.SaveChangesAsync();
            return await BuildDetailAsync(run, user);
        }

        public async Task<PayrollDetailDto> DeleteAdjustmentAsync(int adjustmentId)
        {
            var adj = await db.PayrollAdjustments.Include(a => a.PayrollRun).ThenInclude(r => r.Adjustments)
                .FirstOrDefaultAsync(a => a.Id == adjustmentId) ?? throw new NotFoundException("Adjustment not found.");
            var run = adj.PayrollRun;
            EnsureDraft(run);

            run.Adjustments.Remove(adj);
            db.PayrollAdjustments.Remove(adj);
            run.AdjustmentsTotal = AdjTotal(run.Adjustments);
            run.FinalNet = ComputeFinal(run.AutoNet, run.AdjustmentsTotal, run.NetOverride);
            await db.SaveChangesAsync();

            return await BuildDetailAsync(run, await GetUserAsync(run.UserId));
        }

        public async Task<PayrollDetailDto> SetNetOverrideAsync(int userId, int year, int month, NetOverrideDto dto)
        {
            var user = await GetUserAsync(userId);
            var run = await GetOrCreateRunAsync(userId, year, month, refreshDraft: true);
            EnsureDraft(run);

            if (dto.NetOverride.HasValue && string.IsNullOrWhiteSpace(dto.Reason))
                throw new BadRequestException("A reason is required when overriding the net.");

            run.NetOverride = dto.NetOverride;
            run.OverrideReason = dto.NetOverride.HasValue ? dto.Reason!.Trim() : null;
            run.FinalNet = ComputeFinal(run.AutoNet, run.AdjustmentsTotal, run.NetOverride);
            await db.SaveChangesAsync();
            return await BuildDetailAsync(run, user);
        }

        public async Task<PayrollDetailDto> RecalculateAsync(int userId, int year, int month)
        {
            var user = await GetUserAsync(userId);
            var run = await db.PayrollRuns.Include(r => r.Adjustments)
                .FirstOrDefaultAsync(r => r.UserId == userId && r.Year == year && r.Month == month);

            if (run == null) return await GetDetailAsync(userId, year, month);

            // Explicit recalculation: unlocks payout and recalculates from current settings
            if (run.Status == PayrollStatus.Paid)
            {
                var exp = await db.Expenses.Where(e => e.PayrollRunId == run.Id).ToListAsync();
                db.Expenses.RemoveRange(exp);
                run.Status = PayrollStatus.Draft;
                run.PaidAt = null;
                run.PaidByUserId = null;
            }

            await FillSnapshotAsync(run, await GetOrCreateProfileEntityAsync(userId));
            await db.SaveChangesAsync();
            return await BuildDetailAsync(run, user);
        }

        // ================= Payout =================
        public async Task<PayrollDetailDto> PayAsync(int userId, int year, int month, int adminId)
        {
            var user = await GetUserAsync(userId);
            var run = await GetOrCreateRunAsync(userId, year, month, refreshDraft: true);

            if (run.Status == PayrollStatus.Paid) throw new ConflictException("Already paid.");

            var profile = await GetOrCreateProfileEntityAsync(userId);
            var c = await CalculateAsync(profile, year, month);
            if (c.MissingCheckOut > 0)
                throw new BadRequestException($"There are {c.MissingCheckOut} day(s) with missing check-out. Fix them first.");

            var (_, to) = MonthRange(year, month);
            if (DateTime.UtcNow.Date < to.AddDays(-1) && run.NetOverride == null)
            {
                // Month has not ended yet: allowed only if admin is aware. (Can be turned into a frontend warning)
                throw new BadRequestException("The month has not ended yet.");
            }

            await FillSnapshotAsync(run, profile);            // final snapshot

            if (run.FinalNet < 0)
                throw new BadRequestException("Final net is negative. Adjust it (override or adjustment) before paying.");

            run.Status = PayrollStatus.Paid;
            run.PaidAt = DateTime.UtcNow;
            run.PaidByUserId = adminId;
            await db.SaveChangesAsync();

            db.Expenses.Add(new Expense
            {
                Date = DateTime.UtcNow,
                Amount = run.FinalNet,
                Category = "Salary",
                Description = $"{user.FirstName} {user.LastName} salary - {month:00}/{year}",
                PayrollRunId = run.Id,
                CreatedByUserId = adminId
            });
            await db.SaveChangesAsync();

            return await BuildDetailAsync(run, user);
        }
    }
}

