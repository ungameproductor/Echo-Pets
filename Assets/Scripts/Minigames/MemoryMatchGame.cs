using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoPets.Minigames
{
    /// <summary>
    /// One card on the Memory Match board.
    /// </summary>
    [Serializable]
    public class MemoryCard
    {
        public int index;
        public int pairId;
        public bool isFaceUp;
        public bool isMatched;
    }

    /// <summary>
    /// Memory Match session: flip two cards, find pairs. Mistakes and slow clears lower the score.
    /// </summary>
    public class MemoryMatchGame : MinigameSession
    {
        public const string GameID = "memory_match";

        /// <summary> Fired whenever card face-up / matched state changes. </summary>
        public event Action<IReadOnlyList<MemoryCard>> OnBoardChanged;

        /// <summary> Fired after a two-card reveal (firstIndex, secondIndex, wasMatch, mistakeCount). </summary>
        public event Action<int, int, bool, int> OnPairResolved;

        private readonly List<MemoryCard> _cards = new List<MemoryCard>();
        private int _firstFlippedIndex = -1;
        private int _secondFlippedIndex = -1;
        private int _matchedPairs;
        private int _mistakeCount;
        private int _pairCount;
        private int _columns;
        private float _timer;
        private float _elapsedPlayTime;
        private bool _resolvingMismatch;

        public MemoryMatchGame()
        {
            Type = MinigameType.MemoryMatch;
            MinigameID = GameID;
        }

        public IReadOnlyList<MemoryCard> Cards => _cards;
        public int PairCount => _pairCount;
        public int Columns => _columns;
        public int MistakeCount => _mistakeCount;
        public int MatchedPairs => _matchedPairs;

        public override void StartSession(int difficulty)
        {
            Difficulty = Mathf.Clamp(difficulty, 1, 5);
            Score = 0;
            CurrentRound = 0;
            TotalRounds = 1;
            _matchedPairs = 0;
            _mistakeCount = 0;
            _elapsedPlayTime = 0f;
            _firstFlippedIndex = -1;
            _secondFlippedIndex = -1;
            _resolvingMismatch = false;
            _pairCount = GetPairCount(Difficulty);
            _columns = GetColumnCount(Difficulty);
            BuildShuffledBoard();
            BeginCountdown();
        }

        public override void Tick(float deltaTime)
        {
            if (!IsActive) return;

            _timer += deltaTime;

            switch (Phase)
            {
                case MinigamePhase.Countdown:
                    CountdownValue = Mathf.Ceil(Mathf.Max(0f, 3f - _timer));
                    if (_timer >= 3f)
                    {
                        _timer = 0f;
                        SetPhase(MinigamePhase.Playing, $"Find {_pairCount} pairs. Tap a card to flip it.");
                        RaiseBoardChanged();
                    }
                    break;

                case MinigamePhase.Playing:
                    _elapsedPlayTime += deltaTime;
                    if (_resolvingMismatch && _timer >= 0.75f)
                    {
                        HideUnresolvedCards();
                    }
                    break;
            }
        }

        public override void SubmitTap()
        {
            // Memory Match requires a card index. Use SelectIndex from UI or number keys.
        }

        public override void SelectIndex(int index)
        {
            if (Phase != MinigamePhase.Playing || _resolvingMismatch) return;
            if (index < 0 || index >= _cards.Count) return;

            MemoryCard card = _cards[index];
            if (card.isFaceUp || card.isMatched) return;

            card.isFaceUp = true;
            RaiseBoardChanged();

            if (_firstFlippedIndex < 0)
            {
                _firstFlippedIndex = index;
                SetPhase(MinigamePhase.Playing, "Pick a second card.");
                return;
            }

            _secondFlippedIndex = index;
            ResolvePair();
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
                    ? "You left Memory Match. No rewards this time."
                    : $"Memory Match complete! {_mistakeCount} mistakes, score {Score}."
            };
        }

        /// <summary> Pair count for a difficulty (8–24 cards). </summary>
        public static int GetPairCount(int difficulty)
        {
            switch (Mathf.Clamp(difficulty, 1, 5))
            {
                case 1: return 4;
                case 2: return 6;
                case 3: return 8;
                case 4: return 10;
                default: return 12;
            }
        }

        public static int GetColumnCount(int difficulty)
        {
            int pairs = GetPairCount(difficulty);
            if (pairs <= 8) return 4;
            if (pairs <= 10) return 5;
            return 6;
        }

        public static int GetScoreThreshold(int difficulty)
        {
            int clamped = Mathf.Clamp(difficulty, 1, 5);
            return 250 * clamped + GetPairCount(clamped) * 40;
        }

        private void BeginCountdown()
        {
            _timer = 0f;
            CountdownValue = 3f;
            SetPhase(MinigamePhase.Countdown, $"Memory Match — {_pairCount} pairs. Get ready!");
        }

        private void BuildShuffledBoard()
        {
            _cards.Clear();
            List<int> pairIds = new List<int>(_pairCount * 2);
            for (int pair = 0; pair < _pairCount; pair++)
            {
                pairIds.Add(pair);
                pairIds.Add(pair);
            }

            for (int i = pairIds.Count - 1; i > 0; i--)
            {
                int swap = UnityEngine.Random.Range(0, i + 1);
                int temp = pairIds[i];
                pairIds[i] = pairIds[swap];
                pairIds[swap] = temp;
            }

            for (int i = 0; i < pairIds.Count; i++)
            {
                _cards.Add(new MemoryCard
                {
                    index = i,
                    pairId = pairIds[i],
                    isFaceUp = false,
                    isMatched = false
                });
            }
        }

        private void ResolvePair()
        {
            MemoryCard first = _cards[_firstFlippedIndex];
            MemoryCard second = _cards[_secondFlippedIndex];
            bool isMatch = first.pairId == second.pairId;

            if (isMatch)
            {
                first.isMatched = true;
                second.isMatched = true;
                _matchedPairs++;
                CurrentRound = _matchedPairs;
                OnPairResolved?.Invoke(_firstFlippedIndex, _secondFlippedIndex, true, _mistakeCount);
                RaiseBoardChanged();
                ClearFlipSelection();

                if (_matchedPairs >= _pairCount)
                {
                    Score = CalculateScore();
                    SetPhase(MinigamePhase.Result, $"All pairs found! {_mistakeCount} mistakes.");
                    Finish(false);
                    return;
                }

                SetPhase(MinigamePhase.Playing, $"Match! {_matchedPairs}/{_pairCount} pairs.");
            }
            else
            {
                _mistakeCount++;
                _resolvingMismatch = true;
                _timer = 0f;
                OnPairResolved?.Invoke(_firstFlippedIndex, _secondFlippedIndex, false, _mistakeCount);
                SetPhase(MinigamePhase.Playing, $"No match. Mistakes: {_mistakeCount}");
            }
        }

        private void HideUnresolvedCards()
        {
            if (_firstFlippedIndex >= 0 && !_cards[_firstFlippedIndex].isMatched)
            {
                _cards[_firstFlippedIndex].isFaceUp = false;
            }

            if (_secondFlippedIndex >= 0 && !_cards[_secondFlippedIndex].isMatched)
            {
                _cards[_secondFlippedIndex].isFaceUp = false;
            }

            _resolvingMismatch = false;
            ClearFlipSelection();
            RaiseBoardChanged();
            SetPhase(MinigamePhase.Playing, "Try another pair.");
        }

        private void ClearFlipSelection()
        {
            _firstFlippedIndex = -1;
            _secondFlippedIndex = -1;
        }

        private int CalculateScore()
        {
            int baseScore = _pairCount * 180 * Difficulty;
            int mistakePenalty = _mistakeCount * 70 * Difficulty;
            int timePenalty = Mathf.FloorToInt(_elapsedPlayTime * 8f);
            return Mathf.Max(0, baseScore - mistakePenalty - timePenalty);
        }

        private void RaiseBoardChanged()
        {
            OnBoardChanged?.Invoke(_cards);
        }
    }
}
