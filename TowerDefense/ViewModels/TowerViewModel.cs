using System;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

public class TowerViewModel : ViewModelBase
{
    private const double TileSize = 40;
    private const double Size = 20;

    private Tower tower;

    public TowerViewModel(Tower tower)
    {
        this.tower = tower;
    }

    public double Diameter
    {
        get
        {
            return Size;
        }
    }

    public double X
    {
        get
        {
            Position position;
            position = this.tower.Position;

            double cornerOfTile;
            cornerOfTile = position.X * TileSize;

            double marge;
            marge = (TileSize - Size) / 2;

            return cornerOfTile + marge;
        }
    }

    public double Y
    {
        get
        {
            Position position;
            position = this.tower.Position;

            double cornerOfTile;
            cornerOfTile = position.Y * TileSize;

            double marge;
            marge = (TileSize - Size) / 2;

            return cornerOfTile + marge;
        }
    }

    public string Color
    {
        get
        {
            if (tower is BasicTower)
            {
                return "DarkCyan";
            }
            else if (tower is SniperTower)
            {
                return "Pink";
            }
            else if (tower is RapidFireTower)
            {
                return "Orange";
            }
            else
            {
                throw new InvalidOperationException("Unknown tower type");
            }
        }
    }
}