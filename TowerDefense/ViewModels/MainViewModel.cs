using System;
using System.Collections.ObjectModel;
using System.IO;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private const double TileSize = 40;

    private const double FrameTime = 1.0 / 30;

    private EnemyManager enemyManager;
    private TowerManager towerManager;
    private DispatcherTimer timer;

    public ObservableCollection<TileViewModel> Tiles { get; }
    public ObservableCollection<EnemyViewModel> Enemies { get; }
    public ObservableCollection<TowerViewModel> Towers { get; }

    public int MapWidth { get; }

    public double MapPixelWidth { get; }
    public double MapPixelHeight { get; }

    public MainViewModel()
    {
        // ----- 1. La carte -----
        string filePath;
        filePath = Path.Combine(AppContext.BaseDirectory, "Models", "Maps", "map1.txt");

        MapLoader loader;
        loader = new MapLoader();

        Map map;
        map = loader.Load(filePath);

        MapWidth = map.Width;
        MapPixelWidth = map.Width * TileSize;
        MapPixelHeight = map.Height * TileSize;

        // ----- 2. Les tours (avant les cases, pour que tout soit prêt au premier clic) -----
        towerManager = new TowerManager(map);
        Towers = new ObservableCollection<TowerViewModel>();

        // ----- 3. Les cases -----
        Tiles = new ObservableCollection<TileViewModel>();

        for (int y = 0; y < map.Height; y = y + 1)
        {
            for (int x = 0; x < map.Width; x = x + 1)
            {
                Tile tile;
                tile = map.GetTile(x, y);

                TileViewModel tileViewModel;
                tileViewModel = new TileViewModel(tile, OnTileClicked);

                Tiles.Add(tileViewModel);
            }
        }

        // ----- 4. Le chemin des ennemis -----
        PathFinder pathFinder;
        pathFinder = new PathFinder();

        EnemyPath path;
        path = pathFinder.FindPath(map);

        // ----- 5. Les ennemis -----
        enemyManager = new EnemyManager();
        Enemies = new ObservableCollection<EnemyViewModel>();

        Enemy enemy;
        enemy = new TankEnemy(path);

        enemyManager.AddEnemy(enemy);

        EnemyViewModel enemyViewModel;
        enemyViewModel = new EnemyViewModel(enemy);

        Enemies.Add(enemyViewModel);

        // ----- 6. La boucle de jeu -----
        timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(FrameTime);
        timer.Tick += OnTick;
        timer.Start();
    }

    // Appelée par une case quand on clique dessus
    private void OnTileClicked(TileViewModel tileViewModel)
    {
        BuildTower(tileViewModel.X, tileViewModel.Y);
    }

    // Essaie de construire une tour sur la case (x, y)
    private void BuildTower(int x, int y)
    {
        Position position;
        position = new Position(x, y);

        Tower tower;
        tower = new BasicTower(position);

        bool built;
        built = towerManager.Build(tower);

        if (built == true)
        {
            TowerViewModel towerViewModel;
            towerViewModel = new TowerViewModel(tower);

            Towers.Add(towerViewModel);
        }
    }

    // Appelée automatiquement 30 fois par seconde par le timer
    private void OnTick(object? sender, EventArgs e)
    {
        // 1. Faire avancer les ennemis
        enemyManager.Update(FrameTime);

        // 2. Faire tirer les tours
        towerManager.Update(FrameTime, enemyManager);

        // 3. Mettre à jour l'affichage des ennemis
        foreach (EnemyViewModel enemyViewModel in Enemies)
        {
            enemyViewModel.Refresh();
        }
    }
}