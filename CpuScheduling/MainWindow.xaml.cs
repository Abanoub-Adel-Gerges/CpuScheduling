using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using CpuScheduling.Models;
using CpuScheduling.Services;
using CpuScheduling.Solvers;
using CpuScheduling.Views;
namespace CpuScheduling;

public partial class MainWindow : Window
{
    private readonly SimulationEngine _engine = new();
    private readonly RandomSimulationGenerator _generator = new();
    private ObservableCollection<ProcessInput> _processes = new()
    {
        new() { Id = "P1", Burst = 24 }, new() { Id = "P2", Burst = 3 }, new() { Id = "P3", Burst = 3 }
    };
    private ObservableCollection<QueueConfig> _queues = new()
    {
        new() { Algorithm = QueueAlgorithm.RR }, new()
    };

    public MainWindow()
    {
        InitializeComponent();
        QueueAlgorithmColumn.ItemsSource = Enum.GetValues<QueueAlgorithm>();
        ProcessGrid.ItemsSource = _processes;
        QueueGrid.ItemsSource = _queues;
        AlgorithmBox.ItemsSource = Enum.GetValues<Algorithm>();
        AlgorithmBox.SelectedItem = Algorithm.FCFS;
    }

    private Algorithm Selected => (Algorithm)AlgorithmBox.SelectedItem;

    private void OnAlgorithmChanged(object sender, SelectionChangedEventArgs e)
    {
        bool priority = Selected == Algorithm.Priority, multi = Selected == Algorithm.MultilevelQueue;
        static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

        QuantumPanel.Visibility = Show(priority || Selected == Algorithm.RR);
        QuantumLabel.Text = priority ? "Quantum for equal priorities (0 = none)" : "Time quantum (q)";
        // Equal priorities run without a quantum unless one is entered.
        QuantumBox.Text = priority ? "0" : "4";
        PreemptiveBox.Visibility = Show(priority);
        AgingPanel.Visibility = Show(priority || multi);
        QueuePanel.Visibility = Show(multi);
        PriorityColumn.Visibility = Show(priority || multi);
        FeedbackBox_Changed(sender, e);
    }

    private void FeedbackBox_Changed(object sender, RoutedEventArgs e)
    {
        // The check box raises this event while the window is still loading.
        if (AlgorithmBox.SelectedItem is null) return;
        bool multi = Selected == Algorithm.MultilevelQueue, feedback = FeedbackBox.IsChecked == true;
        QueueColumn.Visibility = multi && !feedback ? Visibility.Visible : Visibility.Collapsed;
        TimeSlicedBox.IsEnabled = !feedback;
        ClearResults();
    }

    private void OnRun(object sender, RoutedEventArgs e)
    {
        ClearResults();
        try
        {
            var request = BuildRequest();

            var result = _engine.Run(request);
            Chart.Show(result.Gantt);
            ResultGrid.ItemsSource = result.Processes;
            WaitingText.Text = result.AverageWaiting.ToString("F2");
            TurnaroundText.Text = result.AverageTurnaround.ToString("F2");
            SwitchesText.Text = result.ContextSwitches.ToString();
            StatusText.Text = string.Join(Environment.NewLine, StatusAnalyzer.Analyze(result));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Cannot run simulation");
        }
    }

    private SimulationRequest BuildRequest()
    {
        if (!ProcessGrid.CommitEdit(DataGridEditingUnit.Row, true) || !QueueGrid.CommitEdit(DataGridEditingUnit.Row, true))
            throw new ArgumentException("Correct the highlighted table cell. Whole numbers are required.");
        for (int i = 0; i < _processes.Count; i++)
            if (string.IsNullOrWhiteSpace(_processes[i].Id)) _processes[i].Id = $"P{i + 1}";
        ProcessGrid.Items.Refresh();

        bool usesQuantum = QuantumPanel.Visibility == Visibility.Visible;
        return new SimulationRequest(Selected, _processes.ToList(), _queues.ToList(),
            usesQuantum ? Read(QuantumBox) : 0, PreemptiveBox.IsChecked == true,
            AgingPanel.Visibility == Visibility.Visible ? Read(AgingBox) : 0, TimeSlicedBox.IsChecked == true,
            FeedbackBox.IsChecked == true);
    }

    private void OnRandom(object sender, RoutedEventArgs e)
    {
        Apply(_generator.Generate());
        OnRun(sender, e);
    }

    private void Apply(SimulationRequest r)
    {
        ProcessGrid.CancelEdit(DataGridEditingUnit.Row);
        QueueGrid.CancelEdit(DataGridEditingUnit.Row);
        ProcessGrid.ItemsSource = _processes = new(r.Processes);
        if (r.Queues.Count > 0) QueueGrid.ItemsSource = _queues = new(r.Queues);
        AlgorithmBox.SelectedItem = r.Algorithm;
        QuantumBox.Text = r.Quantum.ToString();
        AgingBox.Text = r.Aging.ToString();
        PreemptiveBox.IsChecked = r.Preemptive;
        TimeSlicedBox.IsChecked = r.TimeSliced;
        if (r.Algorithm == Algorithm.MultilevelQueue) FeedbackBox.IsChecked = r.Feedback;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { InitialDirectory = SimulationStorage.Folder, Filter = "Simulation (*.json)|*.json", FileName = "simulation.json" };
        if (dialog.ShowDialog(this) != true) return;
        try { SimulationStorage.Save(dialog.FileName, BuildRequest()); }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Cannot save simulation");
        }
    }

    private void OnLoad(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { InitialDirectory = SimulationStorage.Folder, Filter = "Simulation (*.json)|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            Apply(SimulationStorage.Load(dialog.FileName));
            OnRun(sender, e);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Cannot load simulation");
        }
    }

    private static int Read(TextBox box) => int.TryParse(box.Text, out int value)
        ? value : throw new ArgumentException("Quantum and aging must be whole numbers.");

    private void ClearResults()
    {
        Chart.Clear();
        ResultGrid.ItemsSource = null;
        WaitingText.Text = TurnaroundText.Text = SwitchesText.Text = "-";
        StatusText.Text = "";
    }
}
