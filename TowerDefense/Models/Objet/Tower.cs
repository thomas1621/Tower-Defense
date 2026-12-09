using System.Collections.Generic;
using TowerDefense.Models.Maps;
namespace TowerDefense.Models.Objet;

using System;

public abstract class Tower
{
    public Position Position { get; }
    public double Range { get; }
    public double Damage { get; }
    public double FireRate { get; }
    public int Cost { get; }
    public int SellValue => (int)(Cost * 0.75); // 75% of the cost
    public IStrategy Strategy { get; set; } = new FirstStrategy();
    protected Tower(Position position, double range, double damage, double fireRate, int cost)
    {
        Position = position;
        Range = range;
        Damage = damage;
        FireRate = fireRate;
        Cost = cost;

    }
    private double _delay;

    public void Update(double deltaTime, EnemyManager enemies)
    {
        _delay -= deltaTime;
        if (_delay > 0)
        {
            return;
        }

        List<Enemy> inRange = enemies.GetEnemiesInRange(Position, Range);
        Enemy? target = Strategy.chooseTarget(inRange);
        if (target == null)
        {
            return;
        }

        Attack(target, inRange);
        _delay = 1.0 / FireRate;
    }

    protected abstract void Attack(Enemy target, IReadOnlyList<Enemy> inRange);

}
public class BasicTower : Tower
{
    public BasicTower(Position position) : base(position, range: 5.0, damage: 10.0, fireRate: 1.0, cost: 2)
    {
    }
    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}
public class SniperTower : Tower
{
    public SniperTower(Position position) : base(position, range: 10.0, damage: 20.0, fireRate: 0.5, cost: 3)
    {
    }
    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}
public class RapidFireTower : Tower
{
    public RapidFireTower(Position position) : base(position, range: 4.0, damage: 5.0, fireRate: 2.0, cost: 4)
    {
    }
    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}
public class TowerFactory
{
    public static Tower CreateTower(string towerType, Position position)
    {
        switch (towerType)
        {
            case "BasicTower":
                return new BasicTower(position);
            case "SniperTower":
                return new SniperTower(position);
            case "RapidFireTower":
                return new RapidFireTower(position);
            default:
                throw new ArgumentException($"Unknown tower type: {towerType}");
        }
    }
}
