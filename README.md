# CPU Scheduling Simulator

A WPF desktop application that simulates classic CPU scheduling algorithms from Operating Systems concepts (Silberschatz, Galvin, Gagne).

Built as a faculty project to visualize how different scheduling policies decide which process runs next, and to measure waiting time, turnaround time, context switches, and related metrics.

**Author:** Abanoub Adel Gerges · Section 1 · B.N. 2

---

## Features

- **Algorithms**
  - First-Come, First-Served (FCFS)
  - Shortest Job First (SJF)
  - Shortest Remaining Time (SRT) — preemptive SJF
  - Round Robin (RR) with configurable time quantum
  - Priority scheduling (optional preemption + aging)
  - Multilevel Queue (fixed queues or feedback, with optional time-slicing between queues)

- **Visualization**
  - Colored Gantt chart of the full schedule
  - Per-process table: Start, Completion, Waiting, Turnaround, Response

- **Metrics & analysis**
  - Average waiting time
  - Average turnaround time
  - Context switches and preemptions
  - CPU utilization and throughput
  - Automatic detection of **convoy effect** and **starvation**

- **Workflow**
  - Edit processes in a grid (add / delete rows)
  - Random simulation generator
  - Save / Load complete scenarios as JSON

---

## Screenshots

### FCFS example (lecture slide 10)

![FCFS example](Screenshots/FCFS_Example.png)

### Multilevel Feedback Queue

![Multilevel Feedback](Screenshots/Multilevel_Feedback.png)

---

## Inputs

| Field | Description |
|-------|-------------|
| Process ID | Name of the process (e.g. P1) |
| Arrival | Time the process becomes ready |
| Burst | CPU time required |
| Priority | Used by Priority and Multilevel algorithms |
| Queue | Starting queue for Multilevel (when not using feedback) |

**Algorithm options**

- Time quantum (Round Robin / Priority equal ranks)
- Preemptive flag (Priority)
- Aging interval (Priority) — set to 0 to disable
- Queue list (Multilevel): algorithm, quantum, preemptive, time slice
- Feedback mode or time-slice-between-queues mode

---

## Outputs

| Output | Meaning |
|--------|---------|
| Average waiting time | Mean time spent in the ready queue |
| Average turnaround time | Mean time from arrival to completion |
| Context switches | Number of times the CPU switches processes |
| Gantt chart | Timeline of which process ran in each interval |
| Process results | Start, Completion, Waiting, Turnaround, Response for every process |
| Status panel | Convoy effect, starvation, utilization, throughput, preemptions, longest wait, average response |

### Status messages explained

- **Convoy effect** — short processes wait behind a much longer FCFS process
- **Starvation** — a process is passed over by 3 or more higher-ranked later arrivals
- **CPU utilization** — percentage of time the CPU was busy
- **Throughput** — processes completed per time unit
- **Preemptions** — times a running process was forced out
- **Longest single wait** — maximum continuous wait any process suffered
- **Average response** — mean time from arrival until first CPU allocation

---

## Project structure

```
CpuScheduling/
├── MainWindow.xaml / .cs     # UI layout, styles, event handlers
├── Models/
│   └── Models.cs             # Enums, ProcessInput, QueueConfig, results
├── Solvers/
│   ├── SimulationEngine.cs   # Core time-step simulation for all algorithms
│   └── Policies.cs           # FCFS, SJF/SRT, RR, Priority selection rules
├── Views/
│   └── GanttChart.cs         # Custom control that draws the Gantt chart
├── Services/
│   ├── RandomSimulationGenerator.cs
│   ├── SimulationStorage.cs  # Save / Load JSON
│   └── StatusAnalyzer.cs     # Convoy, starvation, utilization text
└── Simulations/              # Pre-built lecture examples (.json)
```

### What each important file does

| File | Role |
|------|------|
| `Models.cs` | All data types: algorithms, process rows, queue config, Gantt segments, final results |
| `Policies.cs` | Selection rules. Lower rank is scheduled first. Includes aging for priority |
| `SimulationEngine.cs` | Single engine that runs every algorithm (multilevel = multiple policies) |
| `GanttChart.cs` | Builds colored time blocks with start/end labels |
| `StatusAnalyzer.cs` | Produces the human-readable status lines after a run |
| `SimulationStorage.cs` | Serializes / deserializes `SimulationRequest` to JSON |
| `RandomSimulationGenerator.cs` | Creates random processes and queues for quick exploration |

---

## Requirements

- Windows
- .NET 8 (Windows Desktop / WPF)
- Visual Studio 2022 or later (or `dotnet` CLI)

---

## How to run

```bash
# Clone
git clone https://github.com/Abanoub-Adel-Gerges/CpuScheduling.git
cd CpuScheduling

# Build & run
dotnet run --project CpuScheduling.csproj
```

Or open the solution in Visual Studio and press F5.

---

## Using the app

1. Choose an algorithm from the dropdown.
2. Enter processes in the grid (type in the empty row to add; Delete key to remove).
3. Set quantum / priority / aging / queues when the corresponding controls appear.
4. Click **Run simulation**.
5. Inspect the metric cards, Gantt chart, results table, and status text.
6. Use **Random simulation** for a quick random scenario.
7. **Save current simulation** / **Load simulation** to keep lecture examples or your own tests.

Pre-built JSON files for the lecture examples live in the `Simulations` folder (FCFS, SJF, SRT, RR, Priority, Multilevel Feedback, starvation cases, etc.).

---

## License

This project was created for academic purposes (faculty Operating Systems course).
Feel free to use and modify it for learning.
