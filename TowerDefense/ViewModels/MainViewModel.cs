using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Models;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;
using TowerDefense.Models.Waves;
using TowerDefense.Models.Scores;

namespace TowerDefense.ViewModels;

// Le ViewModel principal : fait le lien entre le Model (carte, tours, ennemis, or, base, vagues, scores)
// et la Vue (MainWindow.axaml). Contient aussi la boucle de jeu.
public class MainViewModel : ViewModelBase
{
    // Taille d'une case en pixels
    private const double TileSize = 40;

    // Durée d'une image : 1/30 de seconde → 30 images par seconde
    private const double FrameTime = 1.0 / 30;

    // "= null!" : ces attributs sont remplis dans StartNewGame() (et pas dans le constructeur lui-même).
    // Le compilateur croit qu'ils pourraient rester null → le "!" lui dit "fais-moi confiance".
    private EnemyManager enemyManager = null!;
    private TowerManager towerManager = null!;

    // "DispatcherTimer?" : vaut null avant la toute première partie
    private DispatcherTimer? timer;
    private Economy economy = null!;

    // Gère l'enchaînement des vagues (compte à rebours, apparition des ennemis)
    private WaveManager waveManager = null!;

    // La base du joueur (ses PV)
    private PlayerBase playerBase = null!;

    // Les meilleurs scores (sauvegardés dans un fichier)
    private ScoreManager scoreManager = null!;

    // Le score de la partie qui vient de se terminer
    private string finalScoreText = "";

    // Le type de tour qu'on construira au prochain clic sur une case libre
    private string selectedTowerType = "BasicTower";

    // La stratégie de ciblage choisie par le joueur, appliquée à TOUTES les tours.
    // Remplie dans StartNewGame avec Strategies[0],
    // pour que ce soit le MÊME objet que celui de la liste du menu déroulant.
    private IStrategy selectedStrategy = null!;

    // La tour construite sur laquelle on a cliqué.
    // "TowerViewModel?" : le "?" veut dire qu'elle peut valoir null (aucune tour sélectionnée).
    private TowerViewModel? selectedTower;

    // L'état de la fin de partie
    private bool isGameOver = false;   // la partie est-elle finie (gagnée OU perdue) ?
    private bool isGameWon = false;    // si elle est finie : est-ce une victoire ?

    // La partie est-elle en pause ? (le timer est alors arrêté)
    private bool isPaused = false;

    // Le multiplicateur de vitesse : 1 = normal, 2 = vitesse doublée
    private double gameSpeed = 1;

    // "ObservableCollection" : une liste qui prévient la Vue toute seule
    // quand on ajoute ou retire un élément (pas besoin d'OnPropertyChanged).
    public ObservableCollection<TileViewModel> Tiles { get; } = new ObservableCollection<TileViewModel>();
    public ObservableCollection<EnemyViewModel> Enemies { get; } = new ObservableCollection<EnemyViewModel>();
    public ObservableCollection<TowerViewModel> Towers { get; } = new ObservableCollection<TowerViewModel>();

    // Les 3 stratégies de ciblage proposées dans le menu déroulant (pattern Strategy).
    // "List" suffit : la liste ne change jamais pendant la partie.
    // "{ ..., ..., ... }" (initialiseur de collection) = raccourci pour faire un Add de chaque élément.
    public List<IStrategy> Strategies { get; } = new List<IStrategy>
    {
        new FirstEnemyStrategy(),
        new FastestEnemyStrategy(),
        new StrongestEnemyStrategy()
    };

    // Les boutons de choix du type de tour
    public RelayCommand SelectBasicTowerCommand { get; }
    public RelayCommand SelectCannonTowerCommand { get; }
    public RelayCommand SelectFrostTowerCommand { get; }

    // Les boutons du panneau de la tour sélectionnée
    public RelayCommand UpgradeTowerCommand { get; }
    public RelayCommand SellTowerCommand { get; }

    // Le bouton "Rejouer" de l'écran de fin
    public RelayCommand RestartCommand { get; }

    // Les boutons Pause / Vitesse
    public RelayCommand TogglePauseCommand { get; }
    public RelayCommand ToggleSpeedCommand { get; }

    // Les dimensions de la carte, pour la Vue
    public int MapWidth { get; private set; }
    public double MapPixelWidth { get; private set; }
    public double MapPixelHeight { get; private set; }

    // Les prix affichés sur les boutons.
    // On crée une tour "pour voir" (jamais construite) juste pour lire son prix.
    public int BasicCost
    {
        get
        {
            return TowerFactory.CreateTower("BasicTower", new Position(0, 0)).Cost;
        }
    }

    public int CannonCost
    {
        get
        {
            return TowerFactory.CreateTower("CannonTower", new Position(0, 0)).Cost;
        }
    }

    public int FrostCost
    {
        get
        {
            return TowerFactory.CreateTower("FrostTower", new Position(0, 0)).Cost;
        }
    }

    public string SelectedTowerType
    {
        get
        {
            return selectedTowerType;
        }
    }

    // La stratégie choisie dans le menu déroulant, appliquée à TOUTES les tours.
    // "get" : le menu la lit pour savoir laquelle surligner.
    // "set" : le menu l'écrit quand le joueur en choisit une ("value" = la nouvelle valeur).
    public IStrategy SelectedStrategy
    {
        get
        {
            return selectedStrategy;
        }
        set
        {
            selectedStrategy = value;

            // La stratégie appartient à la tour du MODEL → on passe par .Tower
            foreach (TowerViewModel towerViewModel in Towers)
            {
                towerViewModel.Tower.Strategy = selectedStrategy;
            }

            OnPropertyChanged(nameof(SelectedStrategy));
        }
    }

    // L'or vient du Model : on le relit à chaque fois, il faut juste prévenir la Vue quand il change
    public int Gold
    {
        get
        {
            return economy.Gold;
        }
    }

    // Le texte des vagues affiché à l'écran, selon l'état du WaveManager
    public string WaveText
    {
        get
        {
            switch (waveManager.State)
            {
                // Entre deux vagues : "Vague 2 / 5 dans 3 s"
                case WaveState.Countdown:
                    // "Math.Ceiling" arrondit vers le HAUT (2,1 s → 3 s) : le compteur n'affiche jamais 0 trop tôt
                    int seconds;
                    seconds = (int)Math.Ceiling(waveManager.CountdownRemaining);
                    return "Vague " + (waveManager.CurrentWave + 1) + " / " + waveManager.TotalWaves
                           + " dans " + seconds + " s";

                // Plus aucune vague à lancer
                case WaveState.Finished:
                    return "Toutes les vagues sont terminées !";

                // Pendant une vague : "Vague 2 / 5"
                default:
                    return "Vague " + waveManager.CurrentWave + " / " + waveManager.TotalWaves;
            }
        }
    }

    // Les PV de la base, pour la Vue (même principe que Gold)
    public int BaseHealth
    {
        get
        {
            return playerBase.Health;
        }
    }

    // La tour sélectionnée, lue par le panneau (SelectedTower.Title, SelectedTower.Damage...)
    public TowerViewModel? SelectedTower
    {
        get
        {
            return selectedTower;
        }
    }

    // Vrai si une tour est sélectionnée → le panneau s'affiche (IsVisible dans le XAML)
    public bool HasSelectedTower
    {
        get
        {
            return selectedTower != null;
        }
    }

    // Vrai quand la partie est finie → l'écran de fin s'affiche (IsVisible dans le XAML)
    public bool IsGameOver
    {
        get
        {
            return isGameOver;
        }
    }

    // Le message de l'écran de fin.
    // On teste isGameWon (et PAS isGameOver, qui est vrai dans les deux cas).
    public string GameOverText
    {
        get
        {
            if (isGameWon)
            {
                return "Victoire !";
            }
            else
            {
                return "Défaite...";
            }
        }
    }

    // Le texte du bouton Pause : il indique l'ACTION que fera le clic
    public string PauseButtonText
    {
        get
        {
            if (isPaused)
            {
                return "Reprendre";
            }
            else
            {
                return "Pause";
            }
        }
    }

    // Le texte du bouton Vitesse : il indique l'ACTION que fera le clic
    // "==" compare (un seul "=" range une valeur)
    public string SpeedButtonText
    {
        get
        {
            if (gameSpeed == 1)
            {
                return "Vitesse x2";
            }
            else
            {
                return "Vitesse x1";
            }
        }
    }

    // Le score de la partie, affiché sur l'écran de fin
    public string FinalScoreText
    {
        get
        {
            return finalScoreText;
        }
    }

    // Les lignes du classement, affichées sur l'écran de fin
    public ObservableCollection<string> BestScores { get; } = new ObservableCollection<string>();

    public MainViewModel()
    {
        // Relier chaque commande à la méthode qu'elle appelle quand on clique
        SelectBasicTowerCommand = new RelayCommand(SelectBasicTower);
        SelectCannonTowerCommand = new RelayCommand(SelectCannonTower);
        SelectFrostTowerCommand = new RelayCommand(SelectFrostTower);
        UpgradeTowerCommand = new RelayCommand(UpgradeSelectedTower);
        SellTowerCommand = new RelayCommand(SellSelectedTower);
        RestartCommand = new RelayCommand(StartNewGame);
        TogglePauseCommand = new RelayCommand(TogglePause);
        ToggleSpeedCommand = new RelayCommand(ToggleSpeed);

        // Les scores sont sauvegardés dans le dossier de l'utilisateur
        // (...\AppData\Local\TowerDefense\scores.json), pour survivre à chaque lancement.
        // Créés UNE seule fois : ils doivent survivre au bouton "Rejouer".
        string scoresPath;
        scoresPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TowerDefense",
            "scores.json");

        scoreManager = new ScoreManager(new JsonScoreRepository(scoresPath));

        StartNewGame();
    }

    // Lance (ou relance) une partie complète. Appelée au démarrage ET par le bouton "Rejouer".
    private void StartNewGame()
    {
        // 0. Remise à zéro de tout ce qui reste de la partie précédente
        if (timer != null)
        {
            timer.Stop();
        }
        Tiles.Clear();
        Enemies.Clear();
        Towers.Clear();
        BestScores.Clear();
        selectedTower = null;
        selectedTowerType = "BasicTower";
        isGameOver = false;
        isGameWon = false;
        finalScoreText = "";
        isPaused = false;   // une nouvelle partie ne commence jamais en pause...
        gameSpeed = 1;      // ...ni en vitesse doublée

        // 1. Charger la carte.
        // "AppContext.BaseDirectory" = le dossier où se trouve le .exe ;
        // "Path.Combine" assemble les morceaux du chemin avec le bon séparateur (\ ou /).
        string mapPath;
        mapPath = Path.Combine(AppContext.BaseDirectory, "Models", "Maps", "map1.txt");

        MapLoader loader;
        loader = new MapLoader();

        Map map;
        map = loader.Load(mapPath);

        MapWidth = map.Width;
        MapPixelWidth = map.Width * TileSize;
        MapPixelHeight = map.Height * TileSize;

        // 2. L'économie, la base et les tours : tout neuf.
        // Pas de type devant : on remplit les ATTRIBUTS déjà déclarés en haut de la classe.
        // (Écrire "PlayerBase playerBase = ..." créerait une variable locale qui cache l'attribut.)
        economy = new Economy(100);
        playerBase = new PlayerBase(25);
        towerManager = new TowerManager(map, economy);

        // Stratégie par défaut : la première de la liste (l'ennemi le plus avancé).
        // "[0]" = l'élément à la position 0, c'est-à-dire le premier.
        selectedStrategy = Strategies[0];

        // 3. Les cases, ligne par ligne (y), puis case par case (x)
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Tile tile;
                tile = map.GetTile(x, y);

                // OnTileClicked est passée en paramètre : la case l'appellera quand on clique dessus
                TileViewModel tileViewModel;
                tileViewModel = new TileViewModel(tile, OnTileClicked);

                Tiles.Add(tileViewModel);
            }
        }

        // 4. Le chemin que suivent les ennemis
        PathFinder pathFinder;
        pathFinder = new PathFinder();

        EnemyPath path;
        path = pathFinder.FindPath(map);

        // 5. Les ennemis.
        // "+=" : abonne une méthode à un événement (pattern Observer) :
        // l'EnemyManager l'appellera tout seul au bon moment.
        // Les deux événements sont des Action<Enemy> → les méthodes doivent être "void Xxx(Enemy enemy)".
        enemyManager = new EnemyManager();
        enemyManager.EnemyKilled += OnEnemyKilled;
        enemyManager.EnemyReachedBase += OnEnemyReachedBase;

        // 6. Les vagues, lues depuis le fichier waves.json
        string wavesPath;
        wavesPath = Path.Combine(AppContext.BaseDirectory, "Models", "Waves", "waves.json");

        WaveConfig waveConfig;
        waveConfig = new WaveLoader().Load(wavesPath);

        // Le WaveManager reçoit : la config des vagues, la factory d'ennemis (pattern Factory),
        // le chemin, et l'EnemyManager où il ajoute les ennemis créés
        waveManager = new WaveManager(waveConfig, EnemyFactory.CreateDefault(), path, enemyManager);

        // À chaque ennemi créé par une vague, on ajoute son ViewModel pour l'afficher
        waveManager.EnemySpawned += OnEnemySpawned;

        // 7. La boucle de jeu : le timer appelle OnTick toutes les FrameTime secondes
        timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(FrameTime);
        timer.Tick += OnTick;
        timer.Start();

        // 8. Prévenir la Vue que tout a changé (or, PV, vagues, écran de fin caché, panneau caché, boutons...)
        OnPropertyChanged(nameof(Gold));
        OnPropertyChanged(nameof(BaseHealth));
        OnPropertyChanged(nameof(WaveText));
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(GameOverText));
        OnPropertyChanged(nameof(FinalScoreText));
        OnPropertyChanged(nameof(SelectedTower));
        OnPropertyChanged(nameof(HasSelectedTower));
        OnPropertyChanged(nameof(SelectedTowerType));
        OnPropertyChanged(nameof(SelectedStrategy));
        OnPropertyChanged(nameof(PauseButtonText));
        OnPropertyChanged(nameof(SpeedButtonText));
    }

    // Appelée par l'EnemyManager quand un ennemi meurt (événement EnemyKilled)
    private void OnEnemyKilled(Enemy enemy)
    {
        economy.Add(enemy.Reward);
        OnPropertyChanged(nameof(Gold));
    }

    // Appelée par le WaveManager à chaque apparition d'un ennemi (événement EnemySpawned)
    private void OnEnemySpawned(Enemy enemy)
    {
        EnemyViewModel enemyViewModel;
        enemyViewModel = new EnemyViewModel(enemy);

        Enemies.Add(enemyViewModel);
    }

    // Appelée par l'EnemyManager quand un ennemi arrive au bout du chemin (événement EnemyReachedBase)
    private void OnEnemyReachedBase(Enemy enemy)
    {
        // C'est la BASE qui encaisse les dégâts de l'ennemi
        playerBase.TakeDamage(enemy.BaseDamage);

        // "BaseHealth" (et pas "Health") : c'est le nom auquel la Vue est liée
        OnPropertyChanged(nameof(BaseHealth));

        // Défaite : la base n'a plus de PV
        if (playerBase.IsDestroyed)
        {
            EndGame(false);
        }
    }

    // Termine la partie. "won" : true = victoire, false = défaite.
    // Une seule méthode pour les deux cas : seul le message change.
    private void EndGame(bool won)
    {
        // Sécurité : si la partie est DÉJÀ finie (ex. 2 ennemis arrivent dans la même image),
        // on ne fait rien → le score n'est pas enregistré deux fois
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        isGameWon = won;

        // "?." : appelle Stop() seulement si timer n'est pas null
        timer?.Stop();   // la partie se fige : plus de OnTick

        // Calculer et enregistrer le score de cette partie (Score.Create = fabrique statique)
        Score score;
        score = Score.Create(waveManager.CurrentWave, playerBase.Health, economy.Gold, won);
        scoreManager.Add(score);

        finalScoreText = "Score : " + score.Points;
        OnPropertyChanged(nameof(FinalScoreText));

        // Remplir le classement affiché
        BestScores.Clear();
        int rank;
        rank = 1;
        foreach (Score best in scoreManager.BestScores)
        {
            string line;
            line = rank + ".  " + best.Points + " pts  -  vague " + best.WaveReached;
            if (best.Won)
            {
                line = line + "  (victoire)";
            }

            // "dd/MM/yyyy" : jour/mois/année (le "MM" majuscule = mois, "mm" minuscule = minutes)
            line = line + "  -  " + best.Date.ToString("dd/MM/yyyy");

            BestScores.Add(line);
            rank = rank + 1;
        }

        // L'écran de fin apparaît (IsGameOver) avec le bon message (GameOverText)
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(GameOverText));
    }

    // ───────────── Pause et vitesse ─────────────

    // Bouton Pause : arrête ou relance le timer.
    // Pendant la pause, on peut toujours construire, améliorer et revendre (les clics ne passent pas par OnTick).
    private void TogglePause()
    {
        // On ne met pas en pause (et on ne relance pas) une partie terminée
        if (isGameOver)
        {
            return;
        }

        if (isPaused)
        {
            timer?.Start();
            isPaused = false;
        }
        else
        {
            timer?.Stop();
            isPaused = true;
        }

        OnPropertyChanged(nameof(PauseButtonText));
    }

    // Bouton Vitesse : bascule entre x1 et x2.
    // Le timer garde le même rythme : c'est le deltaTime donné au Model qui est doublé (voir OnTick).
    private void ToggleSpeed()
    {
        if (gameSpeed == 1)
        {
            gameSpeed = 2;
        }
        else
        {
            gameSpeed = 1;
        }

        OnPropertyChanged(nameof(SpeedButtonText));
    }

    // ───────────── Choix du type de tour à construire ─────────────

    private void SelectTowerType(string towerType)
    {
        selectedTowerType = towerType;
        OnPropertyChanged(nameof(SelectedTowerType));
    }

    private void SelectBasicTower()
    {
        SelectTowerType("BasicTower");
    }

    private void SelectCannonTower()
    {
        SelectTowerType("CannonTower");
    }

    private void SelectFrostTower()
    {
        SelectTowerType("FrostTower");
    }

    // ───────────── Clic sur une case ─────────────

    // Un clic sur une case sélectionne la tour qui s'y trouve, ou construit si la case est libre
    private void OnTileClicked(TileViewModel tile)
    {
        // Partie finie : on ne construit plus et on ne sélectionne plus rien
        if (isGameOver)
        {
            return;
        }

        Position position;
        position = new Position(tile.X, tile.Y);

        // Y a-t-il déjà une tour sur cette case ? (null si non)
        Tower? tower;
        tower = towerManager.GetTowerAt(position);

        if (tower != null)
        {
            SelectTower(FindTowerViewModel(tower));
        }
        else
        {
            SelectTower(null);
            BuildTower(tile.X, tile.Y);
        }
    }

    // Retrouve le TowerViewModel qui représente cette tour du Model.
    // "==" entre deux objets (des classes) : vrai si c'est le MÊME objet en mémoire.
    private TowerViewModel? FindTowerViewModel(Tower tower)
    {
        foreach (TowerViewModel towerViewModel in Towers)
        {
            if (towerViewModel.Tower == tower)
            {
                return towerViewModel;
            }
        }
        return null;
    }

    // Change la sélection (null = désélectionner) et prévient la Vue
    private void SelectTower(TowerViewModel? tower)
    {
        selectedTower = tower;
        OnPropertyChanged(nameof(SelectedTower));
        OnPropertyChanged(nameof(HasSelectedTower));
    }

    // ───────────── Panneau de la tour sélectionnée ─────────────

    // Bouton "Améliorer"
    private void UpgradeSelectedTower()
    {
        if (selectedTower == null)
        {
            return;
        }

        // Upgrade renvoie false s'il n'y a pas assez d'or
        bool upgraded;
        upgraded = towerManager.Upgrade(selectedTower.Tower);

        if (upgraded)
        {
            selectedTower.Refresh();           // le panneau affiche les nouvelles stats
            OnPropertyChanged(nameof(Gold));   // l'amélioration a coûté de l'or
        }
    }

    // Bouton "Revendre"
    private void SellSelectedTower()
    {
        if (selectedTower == null)
        {
            return;
        }

        bool sold;
        sold = towerManager.Sell(selectedTower.Tower);

        if (sold)
        {
            // L'ordre compte : on retire AVANT de désélectionner,
            // sinon selectedTower vaudrait déjà null et on ne retirerait rien.
            Towers.Remove(selectedTower);      // le carré disparaît de la carte
            SelectTower(null);                 // le panneau se cache
            OnPropertyChanged(nameof(Gold));   // la revente a rapporté de l'or
        }
    }

    // ───────────── Construction ─────────────

    private void BuildTower(int x, int y)
    {
        Position position;
        position = new Position(x, y);

        // Pattern Factory : la factory crée le bon type de tour à partir de son nom
        Tower tower;
        tower = TowerFactory.CreateTower(selectedTowerType, position);

        // La nouvelle tour suit la stratégie choisie dans le menu (sinon elle garderait celle par défaut).
        // Sans risque même si la construction échoue : la tour est alors simplement oubliée.
        tower.Strategy = selectedStrategy;

        // Build renvoie false si la case n'est pas constructible ou s'il manque de l'or
        bool built;
        built = towerManager.Build(tower);

        if (built)
        {
            OnPropertyChanged(nameof(Gold));

            TowerViewModel towerViewModel;
            towerViewModel = new TowerViewModel(tower);

            Towers.Add(towerViewModel);
        }
    }

    // ───────────── Boucle de jeu ─────────────

    // Appelée 30 fois par seconde par le DispatcherTimer.
    // "object? sender, EventArgs e" : la signature imposée par l'événement Tick (on ne s'en sert pas).
    private void OnTick(object? sender, EventArgs e)
    {
        // Le temps "vécu" par le Model pendant cette image.
        // En x2, le Model croit qu'il s'est écoulé 2/30 s au lieu de 1/30 s :
        // les ennemis avancent 2x plus loin, les tours rechargent 2x plus vite, le compte à rebours descend 2x plus vite.
        double deltaTime;
        deltaTime = FrameTime * gameSpeed;

        // 1. Les vagues : compte à rebours et apparition des ennemis
        waveManager.Update(deltaTime);
        OnPropertyChanged(nameof(WaveText));

        // 2. Faire avancer les ennemis
        enemyManager.Update(deltaTime);

        // 3. Faire tirer les tours
        towerManager.Update(deltaTime, enemyManager);

        // 4. Retirer du Model les ennemis morts ou arrivés
        //    (c'est ici que EnemyKilled / EnemyReachedBase sont déclenchés → la défaite peut arriver ici)
        enemyManager.RemoveFinishedEnemies();

        // 5. Victoire : toutes les vagues sont passées ET plus aucun ennemi en jeu.
        //    "&&" = "et" : les 3 conditions doivent être vraies.
        //    "!isGameOver" : si la base vient de tomber dans cette même image, c'est une défaite, pas une victoire.
        if (waveManager.State == WaveState.Finished && !enemyManager.HasEnemies && !isGameOver)
        {
            EndGame(true);
        }

        // 6. Mettre à jour l'affichage. On parcourt à l'envers : si on retire un élément,
        //    les suivants ne se décalent pas sous nos pieds.
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            EnemyViewModel enemyViewModel;
            enemyViewModel = Enemies[i];

            if (enemyViewModel.IsGone)
            {
                Enemies.RemoveAt(i);
            }
            else
            {
                enemyViewModel.Refresh();
            }
        }
    }
}