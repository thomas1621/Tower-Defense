using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

// Représente UN ennemi pour la Vue : sa position, sa couleur et sa barre de vie
public class EnemyViewModel : ViewModelBase
{
    // Taille d'une case en pixels (la même que pour les cases de la carte)
    private const double TileSize = 40;

    // Diamètre du rond qui représente l'ennemi
    private const double Size = 20;

    // L'ennemi du Model que ce ViewModel représente
    private Enemy enemy;

    public EnemyViewModel(Enemy enemy)
    {
        this.enemy = enemy;
    }

    // La taille du rond, pour la Vue
    public double Diameter
    {
        get
        {
            return Size;
        }
    }

    // La largeur de la barre de vie, proportionnelle à la vie restante
    public double HealthBarWidth
    {
        get
        {
            return Size * (enemy.Health / enemy.MaxHealth);
        }
    }

    // Position horizontale du coin haut-gauche du rond, en pixels
    public double X
    {
        get
        {
            Position position;
            position = enemy.Position;

            double centerInPixels;
            centerInPixels = (position.X + 0.5) * TileSize;

            return centerInPixels - (Size / 2);
        }
    }

    // Position verticale du coin haut-gauche du rond, en pixels
    public double Y
    {
        get
        {
            Position position;
            position = enemy.Position;

            double centerInPixels;
            centerInPixels = (position.Y + 0.5) * TileSize;

            return centerInPixels - (Size / 2);
        }
    }

    // La couleur vient de l'ennemi lui-même : plus besoin de tester chaque type avec "is"
    public string Color
    {
        get
        {
            return enemy.ColorName;
        }
    }

    // Vrai si l'ennemi est mort ou arrivé à la base : il doit disparaître de l'écran
    public bool IsGone
    {
        get
        {
            if (enemy.IsDead)
            {
                return true;
            }
            if (enemy.HasReachedEnd)
            {
                return true;
            }
            return false;
        }
    }

    // À appeler à chaque image : la Vue relit la position et la barre de vie
    public void Refresh()
    {
        OnPropertyChanged(nameof(X));
        OnPropertyChanged(nameof(Y));
        OnPropertyChanged(nameof(HealthBarWidth));
    }
}
