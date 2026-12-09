using System;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

public class TowerViewModel : ViewModelBase
{
    // Taille d'une case en pixels
    private const double TileSize = 40;

    // Côté du carré qui représente la tour
    private const double Size = 20;

    // La tour du Model que ce ViewModel représente
    private Tower tower;

    public TowerViewModel(Tower tower)
    {
        this.tower = tower;
    }

    // La taille du carré, pour la Vue
    public double Diameter
    {
        get
        {
            return Size;
        }
    }

    // Position horizontale du coin haut-gauche du carré, en pixels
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

    // Position verticale du coin haut-gauche du carré, en pixels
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

    // La couleur selon le type de tour
    public string Color
    {
        get
        {
            if (tower is BasicTower)
            {
                return "DarkCyan";
            }
            else if (tower is CannonTower)
            {
                return "Black";
            }
            else if (tower is FrostTower)
            {
                return "DeepSkyBlue";
            }
            else
            {
                throw new InvalidOperationException("Unknown tower type");
            }
        }
    }
}