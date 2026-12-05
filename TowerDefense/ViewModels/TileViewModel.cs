using System;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Models.Maps;

namespace TowerDefense.ViewModels;

public class TileViewModel : ViewModelBase
{
    private Tile tile;

    private Action<TileViewModel> onClick;

    // La commande que le bouton de la Vue déclenche au clic
    public RelayCommand ClickCommand { get; }

    public TileViewModel(Tile tile, Action<TileViewModel> onClick)
    {
        this.tile = tile;
        this.onClick = onClick;
        ClickCommand = new RelayCommand(Click);
    }

    public int X
    {
        get
        {
            return this.tile.X;
        }
    }

    public int Y
    {
        get
        {
            return this.tile.Y;
        }
    }

    public string Color
    {
        get
        {
            if (tile is StartTile)
            {
                return "Blue";
            }
            if (tile is EndTile)
            {
                return "Red";
            }
            if (tile is PathTile)
            {
                return "Brown";
            }
            if (tile is BuildableTile)
            {
                return "Gray";
            }
            if (tile is GrassTile)
            {
                return "Green";
            }

            return "Black";
        }
    }

    // Appelée par ClickCommand quand on clique sur la case
    private void Click()
    {
        onClick(this);
    }
}