using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TowerDefense.Models.Scores;

public class JsonScoreRepository : IScoreRepository
{
    private readonly string _filePath;

    public JsonScoreRepository(string filePath)
    {
        _filePath = filePath;
    }

    public List<Score> Load()
    {
        // Première partie : pas encore de fichier → aucun score
        if (!File.Exists(_filePath))
        {
            return new List<Score>();
        }

        try
        {
            string json = File.ReadAllText(_filePath);
            List<Score>? scores = JsonSerializer.Deserialize<List<Score>>(json);
            return scores ?? new List<Score>();
        }
        catch (JsonException)
        {
            // Fichier abîmé : on repart de zéro plutôt que de faire planter le jeu
            return new List<Score>();
        }
    }

    public void Save(List<Score> scores)
    {
        // Crée le dossier s'il n'existe pas encore
        string? folder = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        JsonSerializerOptions options = new JsonSerializerOptions();
        options.WriteIndented = true;   // fichier lisible, avec des retours à la ligne

        File.WriteAllText(_filePath, JsonSerializer.Serialize(scores, options));
    }
}