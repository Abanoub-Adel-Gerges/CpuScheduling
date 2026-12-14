using CpuScheduling.Models;
namespace CpuScheduling.Services;

public static class StatusAnalyzer
{
    public static IEnumerable<string> Analyze(SimulationResult r)
    {
        // Convoy effect: a short process could not start until a much longer block ahead of it ended.
        var convoy = r.Processes.Where(p => r.Gantt.Any(g => g.ProcessId != null && g.ProcessId != p.Id
            && p.Arrival < g.End && p.Start >= g.End && g.End - g.Start >= 3 * p.Burst)).Select(p => p.Id).ToList();
        yield return convoy.Count > 0
            ? $"Convoy effect: {string.Join(", ", convoy)} waited behind a much longer process."
            : "No convoy effect.";

        double averageBurst = r.Processes.Average(p => p.Burst);
        var starved = r.Processes.Where(p => r.Overtaken.Contains(p.Id) && p.Waiting > 2 * averageBurst).Select(p => p.Id).ToList();
        yield return starved.Count > 0
            ? $"Starvation risk: {string.Join(", ", starved)} waited long while later arrivals ran first."
            : "No starvation detected.";

        int end = r.Gantt[^1].End, idle = r.Gantt.Where(g => g.ProcessId == null).Sum(g => g.End - g.Start);
        yield return $"CPU utilization {100.0 * (end - idle) / end:F1}%, idle time {idle}, throughput {(double)r.Processes.Count / end:F3} processes per time unit.";
        yield return $"Preemptions: {r.Preemptions}. Longest single wait: {r.LongestWait}. Average response: {r.Processes.Average(p => p.Response):F2}.";
        yield return $"Completed: all {r.Processes.Count} processes finished at time {end}.";
    }
}
