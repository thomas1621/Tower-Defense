using System;
namespace TowerDefense.Models.Scores;

public class Score
{
    public int Points { get; set; }
    public int WaveReached { get; set; }
    public bool Won { get; set; }
    public DateTime Date { get; set; }

    public static Score Create(int waveReached, int baseHealth, int gold, bool won)
    {
        Score score = new Score();
        score.WaveReached = waveReached;
        score.Won = won;
        score.Date = DateTime.Now;
        score.Points = waveReached * 100 + baseHealth * 10 + gold;

        if (won)
        {
            score.Points += 500;
        }
        return score;
    }
}