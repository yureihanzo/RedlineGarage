using RedlineGarage.Core.Models;

namespace RedlineGarage.Core.Services;

public enum ServiceStatus { Ok, DueSoon, Overdue, Unknown }

public record ServiceStatusResult(
    ServiceStatus Status,
    string Summary,          // "2,100 mi left" / "OVERDUE by 340 mi" / "No record yet"
    DateTime? LastDone);

public static class ServiceDueCalculator
{
    public static ServiceStatusResult Evaluate(
        ServiceSchedule schedule, Motorcycle? bike, MaintenanceLog? lastLog, DateTime today)
    {
        if (bike == null || lastLog == null || (!schedule.IntervalDistance.HasValue && !schedule.IntervalMonths.HasValue))
            return new ServiceStatusResult(ServiceStatus.Unknown, "No record yet", lastLog?.Date);

        bool distOverdue = false, distSoon = false, timeOverdue = false, timeSoon = false;
        string distPart = "", timePart = "";

        if (schedule.IntervalDistance.HasValue && bike.Odometer.HasValue && lastLog.Odometer.HasValue)
        {
            int used = bike.Odometer.Value - lastLog.Odometer.Value;
            int interval = schedule.IntervalDistance.Value;
            if (used >= interval) { distOverdue = true; distPart = $"OVERDUE by {used - interval:N0} mi"; }
            else if (used >= interval * 0.8) { distSoon = true; distPart = $"{interval - used:N0} mi left"; }
            else distPart = $"{interval - used:N0} mi left";
        }

        if (schedule.IntervalMonths.HasValue)
        {
            int monthsUsed = (int)((today - lastLog.Date).TotalDays / 30.44);
            int interval = schedule.IntervalMonths.Value;
            if (monthsUsed >= interval) { timeOverdue = true; timePart = $"OVERDUE by {monthsUsed - interval} mo"; }
            else if (monthsUsed >= (int)(interval * 0.8)) { timeSoon = true; timePart = $"{interval - monthsUsed} mo left"; }
            else timePart = $"{interval - monthsUsed} mo left";
        }

        var status =
            (distOverdue || timeOverdue) ? ServiceStatus.Overdue :
            (distSoon || timeSoon) ? ServiceStatus.DueSoon :
            ServiceStatus.Ok;

        string summary = distOverdue || timeOverdue
            ? (distOverdue ? distPart : timePart)
            : string.Join(" · ", new[] { distPart, timePart }.Where(p => p != ""));

        return new ServiceStatusResult(status, string.IsNullOrEmpty(summary) ? "No record yet" : summary, lastLog.Date);
    }
}