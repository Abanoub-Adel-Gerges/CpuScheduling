using CpuScheduling.Models;
namespace CpuScheduling.Services;

public class RandomSimulationGenerator
{
    private readonly Random _random = new();

    public SimulationRequest Generate()
    {
        var algorithm = Pick<Algorithm>();
        bool feedback = algorithm == Algorithm.MultilevelQueue && _random.Next(2) == 0;
        var queues = Enumerable.Range(0, _random.Next(2, 4)).Select(_ => new QueueConfig
        {
            Algorithm = Pick<QueueAlgorithm>(), Quantum = _random.Next(2, 7),
            Preemptive = _random.Next(2) == 0, TimeSlice = _random.Next(4, 13)
        }).ToList();
        // A feedback queue uses round robin levels with a growing quantum, ending in FCFS.
        if (feedback)
        {
            int quantum = _random.Next(2, 5);
            for (int i = 0; i < queues.Count; i++)
            {
                queues[i].Algorithm = i == queues.Count - 1 ? QueueAlgorithm.FCFS : QueueAlgorithm.RR;
                queues[i].Quantum = quantum << i;
            }
        }
        var processes = Enumerable.Range(1, _random.Next(3, 11)).Select(i => new ProcessInput
        {
            Id = $"P{i}", Arrival = i == 1 ? 0 : _random.Next(0, 13), Burst = _random.Next(1, 16),
            Priority = _random.Next(1, 6), Queue = _random.Next(1, queues.Count + 1)
        }).ToList();

        return new SimulationRequest(algorithm, processes, queues, _random.Next(2, 7),
            _random.Next(2) == 0, 0, !feedback && _random.Next(2) == 0, feedback);
    }

    private T Pick<T>() where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        return values[_random.Next(values.Length)];
    }
}
