using System.Collections.Generic;
namespace TowerDefense.Models.Objet;

public interface IStrategy
{
    string Name { get; }
    Enemy? chooseTarget(IReadOnlyList<Enemy> candidates);

}

public class FirstEnemyStrategy : IStrategy
{
    public string Name => " Ennemi le plus proche de la sortie";
    public Enemy? chooseTarget(IReadOnlyList<Enemy> candidates)
    {
        Enemy? best = null;
        foreach (Enemy enemy in candidates)
        {
            if (best == null || enemy.DistanceTravelled > best.DistanceTravelled)
            {
                best = enemy;
            }
        }
        return best;
    }
}
public class FastestEnemyStrategy : IStrategy
{
    public string Name => " Ennemi le plus rapide ";
    public Enemy? chooseTarget(IReadOnlyList<Enemy> candidates)
    {
        Enemy? best = null;
        foreach (Enemy enemy in candidates)
        {
            if (best == null || enemy.Speed > best.Speed)
            {
                best = enemy;
            }
        }
        return best;
    }
}
public class StrongestEnemyStrategy : IStrategy
{
    public string Name => " Ennemi avec le plus de pv ";
    public Enemy? chooseTarget(IReadOnlyList<Enemy> candidates)
    {
        Enemy? best = null;
        foreach (Enemy enemy in candidates)
        {
            if (best == null || enemy.Health > best.Health)
            {
                best = enemy;
            }
        }
        return best;
    }
}