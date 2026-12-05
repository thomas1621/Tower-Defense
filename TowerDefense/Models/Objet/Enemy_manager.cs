using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

public class EnemyManager
{
    private List<Enemy> enemies;

    public EnemyManager()
    {
        enemies = new List<Enemy>();
    }

    public void AddEnemy(Enemy enemy)
    {
        enemies.Add(enemy);
    }

    public void Update(double deltaTime)
    {
        foreach (var enemy in enemies)
        {
            enemy.Update(deltaTime);
        }
    }
    public List<Enemy> GetEnemiesInRange(Position position, double range)
    {
        List<Enemy> enemiesInRange = new List<Enemy>();
        foreach (var enemy in enemies)
        {
            if (!enemy.IsDead && enemy.Position.DistanceTo(position) <= range)
            {
                enemiesInRange.Add(enemy);
            }


        }
        return enemiesInRange;
    }
}
