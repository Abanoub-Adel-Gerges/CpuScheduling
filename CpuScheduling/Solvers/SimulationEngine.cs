using CpuScheduling.Models;
namespace CpuScheduling.Solvers;

/// <summary>Runs every algorithm. A single-queue algorithm is a multilevel queue with one level.</summary>
public class SimulationEngine
{
    private const int MaxProcesses = 50, MaxValue = 1000;

    public SimulationResult Run(SimulationRequest request)
    {
        Validate(request);
        bool multi = request.Algorithm == Algorithm.MultilevelQueue;
        var policies = multi
            ? request.Queues.Select(q => PolicyFactory.Create(q.Algorithm, q.Quantum, q.Preemptive, request.Aging)).ToList()
            : new() { PolicyFactory.Create(Enum.Parse<QueueAlgorithm>(request.Algorithm.ToString()),
                        request.Quantum, request.Preemptive, request.Aging) };

        bool feedback = multi && request.Feedback;
        bool timeSliced = multi && request.TimeSliced && !feedback;

        var all = request.Processes.Select(p => new ProcessState
            { Input = p, Remaining = p.Burst, Level = multi && !feedback ? p.Queue - 1 : 0 }).ToList();
        var ready = new List<ProcessState>();
        var gantt = new List<Segment>();
        ProcessState? running = null;
        int now = 0, order = 0, level = 0, sliceUsed = 0, preemptions = 0, longestWait = 0;
        // Upper bound on the schedule length, which guarantees termination.
        int limit = all.Max(p => p.Input.Arrival) + all.Sum(p => p.Input.Burst);

        void Enqueue(ProcessState p, bool toBack)
        {
            if (toBack) p.Order = order++;
            p.ReadySince = now;
            ready.Add(p);
        }
        bool HasWork(int i) => running?.Level == i || ready.Any(p => p.Level == i);

        while (all.Any(p => p.Remaining > 0))
        {
            if (now > limit) throw new InvalidOperationException("Simulation stopped: time limit exceeded.");
            foreach (var p in all.Where(p => p.Input.Arrival == now)) Enqueue(p, true);

            if (running != null && policies[running.Level].Quantum > 0 && running.Used >= policies[running.Level].Quantum)
            {
                // Priority round robin keeps the block whole when no equal or higher priority process is ready.
                var current = running;
                var rule = policies[current.Level];
                if (!feedback && rule is PriorityPolicy && !ready.Any(p => p.Level == current.Level && rule.Rank(p, now) <= current.Rank))
                    current.Used = 0;
                else
                {
                    // Feedback: a process that used its whole quantum moves one queue down.
                    if (feedback && current.Level < policies.Count - 1) current.Level++;
                    preemptions++;
                    Enqueue(current, true);
                    running = null;
                }
            }

            if (ready.Count > 0 || running != null)
            {
                if (timeSliced)
                {
                    if (!HasWork(level) || sliceUsed >= request.Queues[level].TimeSlice)
                    {
                        do level = (level + 1) % policies.Count; while (!HasWork(level));
                        sliceUsed = 0;
                    }
                }
                else level = Enumerable.Range(0, policies.Count).First(HasWork);
            }

            var policy = policies[level];
            var best = ready.Where(p => p.Level == level)
                            .OrderBy(p => policy.Rank(p, now)).ThenBy(p => p.Order).FirstOrDefault();

            if (running != null && (running.Level != level ||
                (policy.Preemptive && best != null && policy.Rank(best, now) < running.Rank)))
            {
                preemptions++;
                Enqueue(running, false);
                running = null;
            }
            // Shortest remaining time compares against the current remaining burst.
            if (running == null && best != null)
            {
                running = best;
                ready.Remove(best);
                longestWait = Math.Max(longestWait, now - best.ReadySince);
                // FCFS and RR give equal ranks, so only rank or queue priority can pass a process over.
                foreach (var w in ready.Where(w => w.Input.Arrival < best.Input.Arrival))
                    if ((!timeSliced && best.Level < w.Level) ||
                        (best.Level == w.Level && policy.Rank(best, now) < policy.Rank(w, now)))
                        w.PassedBy.Add(best.Input.Id);
                best.Rank = policy.Rank(best, now);
                best.Used = 0;
                if (best.Start < 0) best.Start = now;
                gantt.Add(new Segment { ProcessId = best.Input.Id, Queue = multi ? best.Level + 1 : 0, IsFcfs = policy is FcfsPolicy, Start = now, End = now });
            }
            else if (running == null && gantt.LastOrDefault() is not { ProcessId: null })
                gantt.Add(new Segment { Start = now, End = now });

            now++;
            gantt[^1].End = now;
            if (running == null) continue;

            running.Remaining--;
            running.Used++;
            sliceUsed++;
            if (policy is ShortestJobPolicy) running.Rank = running.Remaining;
            if (running.Remaining == 0)
            {
                running.Completion = now;
                running = null;
            }
        }

        var results = all.Select(s =>
        {
            var p = s.Input;
            int turnaround = s.Completion - p.Arrival;
            return new ProcessResult(p.Id, p.Arrival, p.Burst, p.Priority, multi ? s.Level + 1 : p.Queue, s.Start,
                s.Completion, turnaround - p.Burst, turnaround, s.Start - p.Arrival);
        }).ToList();

        // Each new CPU block after the first counts as a switch, as on lecture slide 5.19.
        int switches = Math.Max(0, gantt.Count(g => g.ProcessId != null) - 1);
        return new SimulationResult(gantt, results, switches, preemptions, longestWait,
            all.Where(s => s.PassedBy.Count >= 3).Select(s => s.Input.Id).ToList());
    }

    private static void Validate(SimulationRequest r)
    {
        static void Check(bool ok, string message) { if (!ok) throw new ArgumentException(message); }
        bool multi = r.Algorithm == Algorithm.MultilevelQueue;

        Check(r.Processes.Count is > 0 and <= MaxProcesses, $"Enter between 1 and {MaxProcesses} processes.");
        Check(r.Processes.Select(p => p.Id).Distinct().Count() == r.Processes.Count, "Process names must be unique.");
        Check(r.Processes.All(p => p.Burst is > 0 and <= MaxValue), $"Burst time must be 1 to {MaxValue}.");
        Check(r.Processes.All(p => p.Arrival is >= 0 and <= MaxValue), $"Arrival time must be 0 to {MaxValue}.");
        Check(r.Processes.All(p => p.Priority >= 0), "Priority cannot be negative.");
        Check(r.Quantum is >= 0 and <= MaxValue && r.Aging >= 0, "Quantum and aging must be 0 to 1000.");
        Check(r.Algorithm != Algorithm.RR || r.Quantum > 0, "Round Robin needs a quantum of at least 1.");
        if (!multi) return;
        Check(r.Queues.Count > 0, "Add at least one queue.");
        Check(r.Feedback || r.Processes.All(p => p.Queue >= 1 && p.Queue <= r.Queues.Count), "A process refers to a missing queue.");
        Check(r.Queues.All(q => q.Quantum >= 0 && (q.Algorithm != QueueAlgorithm.RR || q.Quantum > 0)), "RR queues need a quantum of at least 1.");
        Check(r.Feedback || !r.TimeSliced || r.Queues.All(q => q.TimeSlice > 0), "Each queue needs a time slice of at least 1.");
    }
}
