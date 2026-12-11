using System;
using System.IO;
using System.Text.Json;

namespace TowerDefense.Models.Waves;

public class WaveLoader
{
    public WaveConfig Load(string filePath)
    {
        string json = File.ReadAllText(filePath);

        JsonSerializerOptions options = new JsonSerializerOptions();
        options.PropertyNameCaseInsensitive = true;

        WaveConfig? config = JsonSerializer.Deserialize<WaveConfig>(json, options);
        if (config == null || config.Waves.Count == 0)
        {
            throw new InvalidOperationException("Le fichier de vagues est vide ou invalide.");
        }
        return config;
    }
}