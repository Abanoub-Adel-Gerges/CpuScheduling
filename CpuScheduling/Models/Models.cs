namespace CpuScheduling.Models;

public enum Algorithm { FCFS, SJF, SRT, RR, Priority, MultilevelQueue }
public enum QueueAlgorithm { FCFS, SJF, SRT, RR, Priority }

public class ProcessInput
{
    public string Id { get; set; } = "";
    public int Arrival { get; set; }
    public int Burst { get; set; } = 1;
    public int Priority { get; set; } = 1;
    public int Queue { get; set; } = 1;
}

/// <summary>A ready queue definition. Its position in the list is its priority level.</summary>
public class QueueConfig
{
    public QueueAlgorithm Algorithm { get; set; } = QueueAlgorithm.FCFS;
    public int Quantum { get; set; } = 4;
    public bool Preemptive { get; set; }
    public int TimeSlice { get; set; } = 8;
}

public record SimulationRequest(Algorithm Algorithm, IReadOnlyList<ProcessInput> Processes,
    IReadOnlyList<QueueConfig> Queues, int Quantum, bool Preemptive, int Aging, bool TimeSliced, bool Feedback = false);

/// <summary>A Gantt chart block. A null process identifies idle time.</summary>
public class Segment
{
    public string? ProcessId { get; init; }
    public int Start { get; init; }
    public int Queue { get; init; }
    public bool IsFcfs { get; init; }
    public int End { get; set; }
}

public record ProcessResult(string Id, int Arrival, int Burst, int Priority, int Queue,
    int Start, int Completion, int Waiting, int Turnaround, int Response);

public record SimulationResult(IReadOnlyList<Segment> Gantt, IReadOnlyList<ProcessResult> Processes,
    int ContextSwitches, int Preemptions, int LongestWait, IReadOnlyList<string> Overtaken)
{
    public double AverageWaiting => Processes.Average(p => p.Waiting);
    public double AverageTurnaround => Processes.Average(p => p.Turnaround);
}
