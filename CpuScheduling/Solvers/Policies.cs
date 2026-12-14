using CpuScheduling.Models;
namespace CpuScheduling.Solvers;

public class ProcessState
{
    public required ProcessInput Input { get; init; }
    public int Level, Remaining, Order, ReadySince, Used, Rank;
    /// <summary>Later arrivals that were selected ahead of this process because of their rank.</summary>
    public HashSet<string> PassedBy { get; } = new();
    public int Start = -1, Completion;
}

/// <summary>Selection rule of one ready queue. A lower rank is scheduled first.</summary>
public abstract class SchedulingPolicy
{
    public bool Preemptive { get; init; }
    public int Quantum { get; init; }
    public virtual int Rank(ProcessState p, int now) => 0;
}

public sealed class FcfsPolicy : SchedulingPolicy { }
public sealed class RoundRobinPolicy : SchedulingPolicy { }

/// <summary>Shortest job first. The preemptive form is shortest remaining time first.</summary>
public sealed class ShortestJobPolicy : SchedulingPolicy
{
    public override int Rank(ProcessState p, int now) => p.Remaining;
}

/// <summary>Priority scheduling (smallest number first) with optional aging.</summary>
public sealed class PriorityPolicy : SchedulingPolicy
{
    public int Aging { get; init; }
    public override int Rank(ProcessState p, int now) =>
        Aging > 0 ? Math.Max(0, p.Input.Priority - (now - p.ReadySince) / Aging) : p.Input.Priority;
}

public static class PolicyFactory
{
    public static SchedulingPolicy Create(QueueAlgorithm type, int quantum, bool preemptive, int aging) => type switch
    {
        QueueAlgorithm.FCFS => new FcfsPolicy(),
        QueueAlgorithm.SJF => new ShortestJobPolicy(),
        QueueAlgorithm.SRT => new ShortestJobPolicy { Preemptive = true },
        QueueAlgorithm.RR => new RoundRobinPolicy { Quantum = quantum },
        _ => new PriorityPolicy { Quantum = quantum, Preemptive = preemptive, Aging = aging }
    };
}
