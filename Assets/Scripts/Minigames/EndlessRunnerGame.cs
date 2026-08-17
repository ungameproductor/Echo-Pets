using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Minigames
{
    /// <summary>
    /// A ground obstacle in Endless Runner world space (moves toward the player).
    /// </summary>
    [Serializable]
    public class RunnerObstacle
    {
        public float x;
        public float width;
        public float height;
        public bool cleared;
    }

    /// <summary>
    /// Endless Runner session: jump obstacles, speed ramps with time and difficulty.
    /// Crash ends the run. Score comes from distance and cleared obstacles.
    /// </summary>
    public class EndlessRunnerGame : MinigameSession
    {
        public const string GameID = "endless_runner";
        public const float GroundY = 0f;
        public const float PlayerX = 0f;
        public const float PlayerWidth = 0.6f;
        public const float PlayerHeight = 1.0f;
        public const float SpawnX = 12f;
        public const float DespawnX = -3f;

        /// <summary> Fired each tick with pose for a future 2D view (y, grounded, speed, score). </summary>
        public event Action<float, bool, float, int> OnRunnerTick;

        /// <summary> Fired when the player hits an obstacle. </summary>
        public event Action OnCrashed;

        private readonly List<RunnerObstacle> _obstacles = new List<RunnerObstacle>();
        private float _playerY;
        private float _velocityY;
        private bool _grounded = true;
        private float _speed;
        private float _spawnTimer;
        private float _elapsed;
        private int _obstaclesCleared;
        private float _distance;
        private bool _crashed;

        public EndlessRunnerGame()
        {
            Type = MinigameType.EndlessRunner;
            MinigameID = GameID;
            TotalRounds = 1;
        }

        public IReadOnlyList<RunnerObstacle> Obstacles => _obstacles;
        public float PlayerY => _playerY;
        public bool IsGrounded => _grounded;
        public float CurrentSpeed => _speed;
        public float Distance => _distance;
        public int ObstaclesCleared => _obstaclesCleared;

        public override void StartSession(int difficulty)
        {
            Difficulty = Mathf.Clamp(difficulty, 1, 5);
            Score = 0;
            CurrentRound = 0;
            _playerY = GroundY;
            _velocityY = 0f;
            _grounded = true;
            _speed = GetBaseSpeed(Difficulty);
            _spawnTimer = 0.6f;
            _elapsed = 0f;
            _obstaclesCleared = 0;
            _distance = 0f;
            _crashed = false;
            _obstacles.Clear();
            BeginCountdown();
        }

        public override void Tick(float deltaTime)
        {
            if (!IsActive) return;

            switch (Phase)
            {
                case MinigamePhase.Countdown:
                    _elapsed += deltaTime;
                    CountdownValue = Mathf.Ceil(Mathf.Max(0f, 3f - _elapsed));
                    if (_elapsed >= 3f)
                    {
                        _elapsed = 0f;
                        SetPhase(MinigamePhase.Playing, "Jump! Space or tap.");
                    }
                    break;

                case MinigamePhase.Playing:
                    Simulate(deltaTime);
                    break;
            }
        }

        public override void SubmitTap()
        {
            if (Phase != MinigamePhase.Playing || _crashed) return;
            TryJump();
        }

        public override void Abandon()
        {
            if (!IsActive) return;
            Finish(true);
        }

        public override MinigameResult BuildResult(bool abandoned)
        {
            if (!abandoned)
            {
                Score = CalculateScore();
            }

            return new MinigameResult
            {
                type = Type,
                minigameID = MinigameID,
                difficulty = Difficulty,
                score = Score,
                abandoned = abandoned,
                passedThreshold = !abandoned && Score >= GetScoreThreshold(Difficulty),
                message = abandoned
                    ? "You left Endless Runner. No rewards this time."
                    : $"Run over! Distance {_distance:0.0}m, {_obstaclesCleared} jumps cleared, score {Score}."
            };
        }

        public static float GetBaseSpeed(int difficulty)
        {
            return 4.2f + Mathf.Clamp(difficulty, 1, 5) * 0.85f;
        }

        public static int GetScoreThreshold(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return 180 * clamped + 80;
        }

        private void BeginCountdown()
        {
            _elapsed = 0f;
            CountdownValue = 3f;
            SetPhase(MinigamePhase.Countdown, $"Endless Runner — difficulty {Difficulty}. Get ready!");
        }

        private void Simulate(float deltaTime)
        {
            _elapsed += deltaTime;
            _speed = GetBaseSpeed(Difficulty) + _elapsed * (0.22f + Difficulty * 0.06f);
            _distance += _speed * deltaTime;
            Score = CalculateScore();

            ApplyGravity(deltaTime);
            MoveObstacles(deltaTime);
            SpawnObstacles(deltaTime);
            DetectClears();

            if (DetectCrash())
            {
                Crash();
                return;
            }

            OnRunnerTick?.Invoke(_playerY, _grounded, _speed, Score);
            StatusMessage = $"Score {Score}  •  {_distance:0}m  •  {_speed:0.0} m/s";
        }

        private void ApplyGravity(float deltaTime)
        {
            float gravity = -28f - Difficulty * 1.5f;
            if (!_grounded)
            {
                _velocityY += gravity * deltaTime;
                _playerY += _velocityY * deltaTime;
            }

            if (_playerY <= GroundY)
            {
                _playerY = GroundY;
                _velocityY = 0f;
                _grounded = true;
            }
        }

        private void TryJump()
        {
            if (!_grounded) return;

            _grounded = false;
            _velocityY = 11.5f + Difficulty * 0.15f;
        }

        private void SpawnObstacles(float deltaTime)
        {
            _spawnTimer -= deltaTime;
            if (_spawnTimer > 0f) return;

            float minGap = Mathf.Lerp(1.55f, 0.85f, (Difficulty - 1) / 4f);
            float maxGap = minGap + 0.7f;
            _spawnTimer = UnityEngine.Random.Range(minGap, maxGap);

            float height = UnityEngine.Random.Range(0.7f, 0.85f + Difficulty * 0.08f);
            _obstacles.Add(new RunnerObstacle
            {
                x = SpawnX,
                width = UnityEngine.Random.Range(0.45f, 0.7f),
                height = height,
                cleared = false
            });
        }

        private void MoveObstacles(float deltaTime)
        {
            for (int i = _obstacles.Count - 1; i >= 0; i--)
            {
                _obstacles[i].x -= _speed * deltaTime;
                if (_obstacles[i].x + _obstacles[i].width < DespawnX)
                {
                    _obstacles.RemoveAt(i);
                }
            }
        }

        private void DetectClears()
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                RunnerObstacle obstacle = _obstacles[i];
                if (obstacle.cleared) continue;
                if (obstacle.x + obstacle.width < PlayerX - PlayerWidth * 0.5f)
                {
                    obstacle.cleared = true;
                    _obstaclesCleared++;
                    CurrentRound = _obstaclesCleared;
                }
            }
        }

        private bool DetectCrash()
        {
            float playerLeft = PlayerX - PlayerWidth * 0.5f;
            float playerRight = PlayerX + PlayerWidth * 0.5f;
            float playerTop = _playerY + PlayerHeight;

            for (int i = 0; i < _obstacles.Count; i++)
            {
                RunnerObstacle obstacle = _obstacles[i];
                float obsLeft = obstacle.x;
                float obsRight = obstacle.x + obstacle.width;
                float obsTop = GroundY + obstacle.height;

                bool overlapX = playerRight > obsLeft && playerLeft < obsRight;
                bool overlapY = playerTop > GroundY && _playerY < obsTop;
                if (overlapX && overlapY)
                {
                    return true;
                }
            }

            return false;
        }

        private void Crash()
        {
            if (_crashed) return;
            _crashed = true;
            Score = CalculateScore();
            OnCrashed?.Invoke();
            SetPhase(MinigamePhase.Result, "Crash!");
            Finish(false);
        }

        private int CalculateScore()
        {
            return Mathf.Max(0, Mathf.RoundToInt(_distance * 12f) + _obstaclesCleared * 40 * Difficulty);
        }
    }
}
