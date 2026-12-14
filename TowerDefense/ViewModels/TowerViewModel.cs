using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

// Représente UNE tour construite pour la Vue : sa position et sa couleur sur la carte,
// et ses infos pour le panneau de sélection.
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

    // La tour du Model, en lecture seule.
    // Le MainViewModel en a besoin pour towerManager.Upgrade(...) et towerManager.Sell(...).
    public Tower Tower
    {
        get
        {
            return tower;
        }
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
            position = tower.Position;

            // Le coin de la case, puis un décalage pour centrer le carré dans la case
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
            position = tower.Position;

            double cornerOfTile;
            cornerOfTile = position.Y * TileSize;

            double marge;
            marge = (TileSize - Size) / 2;

            return cornerOfTile + marge;
        }
    }

    // La couleur vient de la tour elle-même : plus besoin de tester chaque type avec "is"
    public string Color
    {
        get
        {
            return tower.ColorName;
        }
    }

    // Les infos du panneau : elles relisent la tour à chaque fois, il suffit de prévenir la Vue (Refresh)

    // Le titre du panneau, par exemple "Tour canon - Niveau 2"
    public string Title
    {
        get
        {
            return tower.Name + " - Niveau " + tower.Level;
        }
    }

    public double Damage
    {
        get
        {
            return tower.Damage;
        }
    }

    // En cases
    public double Range
    {
        get
        {
            return tower.Range;
        }
    }

    // Le prix de la prochaine amélioration
    public int UpgradeCost
    {
        get
        {
            return tower.UpgradeCost;
        }
    }

    // L'or rendu si on revend la tour maintenant
    public int SellValue
    {
        get
        {
            return tower.SellValue;
        }
    }

    // À appeler après une amélioration : la Vue relit les infos du panneau.
    // X, Y et Color ne changent jamais, pas besoin de les prévenir.
    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Damage));
        OnPropertyChanged(nameof(Range));
        OnPropertyChanged(nameof(UpgradeCost));
        OnPropertyChanged(nameof(SellValue));
    }
}
