using System.Collections.Generic;
using TowerDefense.Models.Maps;


namespace TowerDefense.Models.Objet;

public class TowerManager
{
    private readonly List<Tower> _towers = new List<Tower>();
    private readonly Map _map;
    private readonly IWallet _wallet;

    public IReadOnlyList<Tower> Towers => _towers;

    public TowerManager(Map map, IWallet wallet)
    {
        _map = map;
        _wallet = wallet;
    }

    // Construit la tour si la case est constructible et libre
    public bool Build(Tower tower)
    {
        int x = (int)tower.Position.X;
        int y = (int)tower.Position.Y;

        if (!_map.IsInside(x, y))
        {
            return false;
        }

        if (_map.GetTile(x, y) is not BuildableTile tile || !tile.IsBuildable)
        {
            return false;
        }
        if (!_wallet.TrySpend(tower.Cost))
        {
            return false;
        }

        tile.Occupy();
        _towers.Add(tower);
        return true;
    }

    // Appelé à chaque frame par la boucle de jeu
    public void Update(double deltaTime, EnemyManager enemies)
    {
        foreach (Tower tower in _towers)
        {
            tower.Update(deltaTime, enemies);
        }
    }
    public bool Sell(Tower tower)
    {
        if (!_towers.Remove(tower))
        {
            return false;
        }
        int x = (int)tower.Position.X;
        int y = (int)tower.Position.Y;
        if (_map.GetTile(x, y) is BuildableTile tile)
        {
            tile.Vacate();
        }
        _wallet.Add(tower.SellValue);
        return true;
    }
}