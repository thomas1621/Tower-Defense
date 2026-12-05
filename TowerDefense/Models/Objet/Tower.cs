using TowerDefense.Models.Objet;
using TowerDefense.Models.Maps;
namespace TowerDefense.Models.Objet;

public abstract class Tower
{
    public Position Position { get; }
    public double Range { get; }
    public double Damage { get; }
    public double FireRate { get; }
    public int Cost { get; }
    public IStrategy Strategy { get; set; } = new FirstStrategy();
    protected Tower(Position position, double range, double damage, double fireRate, int cost)
    {
        Position = position;
        Range = range;
        Damage = damage;
        FireRate = fireRate;
        Cost = cost;
    }


}
public class BasicTower : Tower
{
    public BasicTower(Position position) : base(position, range: 5.0, damage: 10.0, fireRate: 1.0, cost: 2)
    {
    }
}
public class SniperTower : Tower
{
    public SniperTower(Position position) : base(position, range: 10.0, damage: 20.0, fireRate: 0.5, cost: 3)
    {
    }
}
public class RapidFireTower : Tower
{
    public RapidFireTower(Position position) : base(position, range: 4.0, damage: 5.0, fireRate: 2.0, cost: 4)
    {
    }
}
