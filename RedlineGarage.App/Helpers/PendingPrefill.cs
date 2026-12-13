namespace RedlineGarage.Helpers;

// a one-shot handoff from the DASHBOARD's MARK DONE button to the
// MAINTENANCE tab: "start a log entry for this task on this bike."
// Consumed by MaintenanceView on its next Refresh (tab activation).
public static class PendingPrefill
{
    private static int _bikeId;
    private static string _taskName = "";
    private static bool _hasPending;

    public static void Put(int bikeId, string taskName)
    {
        _bikeId = bikeId;
        _taskName = taskName;
        _hasPending = true;
    }

    public static bool TryTake(out int bikeId, out string taskName)
    {
        bikeId = _bikeId;
        taskName = _taskName;
        bool result = _hasPending;
        _hasPending = false;
        return result;
    }
}