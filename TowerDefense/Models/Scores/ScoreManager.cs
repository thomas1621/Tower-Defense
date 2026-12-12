using System.Collections.Generic;

namespace TowerDefense.Models.Scores;

public class ScoreManager
{
    private const int MaxScoresKept = 10;

    private readonly IScoreRepository _repository;
    private readonly List<Score> _scores;

    // Les meilleurs scores, du plus grand au plus petit (lecture seule pour l'extérieur)
    public IReadOnlyList<Score> BestScores => _scores;

    public ScoreManager(IScoreRepository repository)
    {
        _repository = repository;
        _scores = _repository.Load();
        SortAndTrim();
    }

    // Ajoute un score, garde les 10 meilleurs et sauvegarde.
    // Renvoie le rang (1 = meilleur), ou 0 si le score n'est pas dans le top.
    public int Add(Score score)
    {
        _scores.Add(score);
        SortAndTrim();
        _repository.Save(_scores);

        return _scores.IndexOf(score) + 1;   // IndexOf vaut -1 si absent → 0
    }

    private void SortAndTrim()
    {
        // Tri décroissant : b par rapport à a
        _scores.Sort((a, b) => b.Points.CompareTo(a.Points));

        if (_scores.Count > MaxScoresKept)
        {
            _scores.RemoveRange(MaxScoresKept, _scores.Count - MaxScoresKept);
        }
    }
}