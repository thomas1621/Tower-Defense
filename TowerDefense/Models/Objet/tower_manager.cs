using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

// Gère toutes les tours de la partie : construire, améliorer, revendre, faire tirer.
public class TowerManager
{
    // "readonly" : l'attribut ne peut être rempli qu'une fois (ici ou dans le constructeur).
    // La liste elle-même peut changer (ajouter, retirer), mais on ne peut pas la remplacer par une autre.
    private readonly List<Tower> _towers = new List<Tower>();
    private readonly Map _map;

    // Le portefeuille, vu à travers l'interface IWallet (principe D de SOLID) :
    // le TowerManager ne sait pas que c'est une "Economy", il sait juste payer et rembourser.
    private readonly IWallet _wallet;

    // La liste des tours, en lecture seule pour l'extérieur.
    // "IReadOnlyList" : on peut la lire et la parcourir, mais pas ajouter ni retirer.
    public IReadOnlyList<Tower> Towers => _towers;

    public TowerManager(Map map, IWallet wallet)
    {
        _map = map;
        _wallet = wallet;
    }

    // Renvoie la tour posée à cette position, ou null s'il n'y en a pas.
    // "==" marche ici parce que Position est un "record struct" :
    // il compare les VALEURS (même X et même Y), pas "est-ce le même objet en mémoire".
    public Tower? GetTowerAt(Position position)
    {
        foreach (Tower tower in _towers)
        {
            if (tower.Position == position)
            {
                return tower;
            }
        }
        return null;
    }

    // Construit la tour si la case est constructible et libre, et si le joueur a assez d'or.
    // Renvoie true si c'est fait, false sinon.
    public bool Build(Tower tower)
    {
        // La position est en double : "(int)" la convertit en numéro de case
        int x = (int)tower.Position.X;
        int y = (int)tower.Position.Y;

        // 1. La case doit être dans la carte
        if (!_map.IsInside(x, y))
        {
            return false;
        }

        // 2. La case doit être constructible et libre.
        // "is not BuildableTile tile" vérifie le type ET crée une variable "tile" du bon type en même temps :
        // si la case N'EST PAS une BuildableTile, on s'arrête ;
        // sinon, "tile" est utilisable comme une BuildableTile pour la suite.
        // "||" = "ou" : on s'arrête aussi si la case est déjà occupée.
        if (_map.GetTile(x, y) is not BuildableTile tile || !tile.IsBuildable)
        {
            return false;
        }

        // 3. On paie SEULEMENT après avoir vérifié la case : aucun or perdu sur un mauvais clic.
        // TrySpend vérifie et dépense en une fois, et renvoie false s'il n'y a pas assez d'or.
        if (!_wallet.TrySpend(tower.Cost))
        {
            return false;
        }

        // 4. On occupe la case et on ajoute la tour
        tile.Occupy();
        _towers.Add(tower);
        return true;
    }

    // Appelée à chaque image par la boucle de jeu : chaque tour recharge et tire
    public void Update(double deltaTime, EnemyManager enemies)
    {
        foreach (Tower tower in _towers)
        {
            tower.Update(deltaTime, enemies);
        }
    }

    // Revend la tour : la retire, libère la case et rend une partie de l'or.
    public bool Sell(Tower tower)
    {
        // "Remove" retire la tour de la liste ET renvoie true si elle y était, false sinon.
        if (!_towers.Remove(tower))
        {
            return false;
        }

        int x = (int)tower.Position.X;
        int y = (int)tower.Position.Y;

        // "is BuildableTile tile" : si la case est bien une BuildableTile, on la récupère dans "tile"
        if (_map.GetTile(x, y) is BuildableTile tile)
        {
            tile.Vacate();   // la case redevient libre
        }

        _wallet.Add(tower.SellValue);
        return true;
    }

    // Améliore la tour si elle existe et si le joueur a assez d'or.
    public bool Upgrade(Tower tower)
    {
        // "Contains" : vrai si la tour est bien dans la liste
        if (!_towers.Contains(tower))
        {
            return false;
        }

        // On paie d'abord, et on n'améliore que si le paiement a réussi
        if (!_wallet.TrySpend(tower.UpgradeCost))
        {
            return false;
        }

        tower.Upgrade();
        return true;
    }
}