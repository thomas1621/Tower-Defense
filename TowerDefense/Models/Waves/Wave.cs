using System.Collections.Generic;

namespace TowerDefense.Models.Waves;

// Un groupe : "Count" ennemis du même type, un toutes les "Interval" secondes
public class SpawnGroup
{
    public string Type { get; set; } = "";
    public int Count { get; set; }
    public double Interval { get; set; }
}

// Une vague : une liste de groupes qui passent l'un après l'autre
public class Wave
{
    public List<SpawnGroup> Groups { get; set; } = new List<SpawnGroup>();
}

// Tout le contenu du fichier waves.json
public class WaveConfig
{
    public double DelayBetweenWaves { get; set; } = 10;
    public List<Wave> Waves { get; set; } = new List<Wave>();
}