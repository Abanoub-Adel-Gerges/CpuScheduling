using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using CpuScheduling.Models;
namespace CpuScheduling.Services;

/// <summary>Saves and loads simulation inputs as JSON files.</summary>
public static class SimulationStorage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Folder => Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Simulations")).FullName;

    public static void Save(string path, SimulationRequest request) =>
        File.WriteAllText(path, JsonSerializer.Serialize(request, Options));

    public static SimulationRequest Load(string path)
    {
        var request = JsonSerializer.Deserialize<SimulationRequest>(File.ReadAllText(path), Options);
        if (request?.Processes is null || request.Queues is null
            || request.Processes.Any(p => p is null) || request.Queues.Any(q => q is null))
            throw new JsonException("The file is not a complete simulation.");
        return request;
    }
}
