using System;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

// Représente UNE tour pour la Vue : sa position et sa couleur sur la carte,
// et ses infos pour le panneau de sélection.
// Hérite de ViewModelBase pour pouvoir prévenir la Vue avec OnPropertyChanged.
public class TowerViewModel : ViewModelBase
{
    // "const" : une constante, fixée une fois pour toutes, jamais modifiable.
    // Taille d'une case en pixels
    private const double TileSize = 40;

    // Côté du carré qui représente la tour
    private const double Size = 20;

    // La tour du Model que ce ViewModel représente
    private Tower tower;

    // La tour du Model, en lecture seule (seulement un "get").
    // Le MainViewModel en a besoin pour appeler towerManager.Upgrade(...) et towerManager.Sell(...).
    // Une propriété peut porter le même nom que son type ("Tower Tower") : c'est rare, mais permis.
    public Tower Tower
    {
        get
        {
            return tower;
        }
    }

    public TowerViewModel(Tower tower)
    {
        // "this.tower" = l'attribut ; "tower" seul = le paramètre (même nom, d'où le "this.")
        this.tower = tower;
    }

    // ───────────── Affichage sur la carte ─────────────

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

            // Le coin haut-gauche de la case (numéro de case × taille d'une case)
            double cornerOfTile;
            cornerOfTile = position.X * TileSize;

            // Le décalage pour centrer le carré dans la case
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

    // La couleur selon le type de tour.
    // "is" : vérifie le vrai type de l'objet (une Tower peut être une BasicTower, une CannonTower...).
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
                // "throw" lance une erreur : on ne devrait jamais arriver ici
                throw new InvalidOperationException("Unknown tower type");
            }
        }
    }

    // ───────────── Infos pour le panneau de sélection ─────────────
    // Toutes ces propriétés n'ont qu'un "get" : elles relisent la tour du Model à chaque fois,
    // donc elles sont toujours à jour. Il faut juste prévenir la Vue de les relire (Refresh).

    // Le titre du panneau, par exemple "Cannon Tower — Niveau 2".
    // Le "+" colle les morceaux en un seul texte ; le niveau (int) est converti en texte tout seul.
    public string Title
    {
        get
        {
            return tower.Name + " — Niveau " + tower.Level;
        }
    }

    // Les dégâts actuels (changent avec les améliorations)
    public double Damage
    {
        get
        {
            return tower.Damage;
        }
    }

    // La portée actuelle, en cases (change avec les améliorations)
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

    // À appeler après une amélioration : prévient la Vue que les infos du panneau ont changé.
    // OnPropertyChanged (de ViewModelBase) dit à la Vue : "relis cette propriété".
    // nameof(Title) donne le texte "Title" : si on renomme la propriété, le nom suit automatiquement.
    // (X, Y et Color ne changent jamais, pas besoin de les prévenir.)
    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Damage));
        OnPropertyChanged(nameof(Range));
        OnPropertyChanged(nameof(UpgradeCost));
        OnPropertyChanged(nameof(SellValue));
    }
}