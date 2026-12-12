using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;

namespace TowerDefense.Models.Waves;

public enum WaveState
{
    Countdown,   // pause avant une vague
    Spawning,    // les ennemis apparaissent
    Clearing,    // tous sont apparus, on attend qu'ils disparaissent
    Finished     // toutes les vagues sont terminées
}

public class WaveManager
{
    private readonly WaveConfig _config;
    private readonly EnemyFactory _factory;
    private readonly EnemyPath _path;
    private readonly EnemyManager _enemies;

    // Les ennemis de la vague en cours : (type, secondes à attendre avant son apparition)
    private readonly Queue<(string Type, double Delay)> _queue = new Queue<(string, double)>();
    private double _spawnTimer;

    public WaveState State { get; private set; }
    public int CurrentWave { get; private set; }          // 0 avant la première vague
    public int TotalWaves => _config.Waves.Count;
    public double CountdownRemaining { get; private set; }

    public event Action<Enemy>? EnemySpawned;
    public event Action<int>? WaveStarted;
    public event Action? AllWavesCompleted;

    public WaveManager(WaveConfig config, EnemyFactory factory, EnemyPath path, EnemyManager enemies)
    {
        _config = config;
        _factory = factory;
        _path = path;
        _enemies = enemies;

        // Pause avant la première vague aussi
        State = WaveState.Countdown;
        CountdownRemaining = config.DelayBetweenWaves;
    }

    // Appelée à chaque image par la boucle de jeu
    public void Update(double deltaTime)
    {
        switch (State)
        {
            case WaveState.Countdown:
                CountdownRemaining -= deltaTime;
                if (CountdownRemaining <= 0)
                {
                    StartNextWave();
                }
                break;

            case WaveState.Spawning:
                _spawnTimer -= deltaTime;
                while (_queue.Count > 0 && _spawnTimer <= 0)
                {
                    SpawnNext();
                }
                if (_queue.Count == 0)
                {
                    State = WaveState.Clearing;
                }
                break;

            case WaveState.Clearing:
                if (!_enemies.HasEnemies)
                {
                    EndWave();
                }
                break;
        }
    }

    private void StartNextWave()
    {
        Wave wave = _config.Waves[CurrentWave];   // 0 la première fois → vague n°1
        CurrentWave++;

        foreach (SpawnGroup group in wave.Groups)
        {
            for (int i = 0; i < group.Count; i++)
            {
                _queue.Enqueue((group.Type, group.Interval));
            }
        }

        _spawnTimer = _queue.Count > 0 ? _queue.Peek().Delay : 0;
        State = WaveState.Spawning;
        WaveStarted?.Invoke(CurrentWave);
    }

    private void SpawnNext()
    {
        (string type, double delay) = _queue.Dequeue();

        Enemy enemy = _factory.Create(type, _path);
        _enemies.AddEnemy(enemy);
        EnemySpawned?.Invoke(enemy);

        // On attend le délai du PROCHAIN ennemi
        if (_queue.Count > 0)
        {
            _spawnTimer += _queue.Peek().Delay;
        }
    }

    private void EndWave()
    {
        if (CurrentWave >= TotalWaves)
        {
            State = WaveState.Finished;
            AllWavesCompleted?.Invoke();
        }
        else
        {
            State = WaveState.Countdown;
            CountdownRemaining = _config.DelayBetweenWaves;   // 10 secondes
        }
    }
}