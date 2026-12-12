using System.Collections.Generic;

namespace TowerDefense.Models.Scores;

// Le contrat : "sais-tu charger et sauvegarder des scores ?"
// Le ScoreManager ne sait pas si c'est un fichier JSON, une base de données ou la mémoire.
public interface IScoreRepository
{
    List<Score> Load();
    void Save(List<Score> scores);
}