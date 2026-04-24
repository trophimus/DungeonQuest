// ============================================================
// ActionPredictor.cs  (MACHINE LEARNING)
//
// PURPOSE:
//   Implements a Naive Bayes classifier that learns which combat
//   action (Attack, Special, Heal, Flee) tends to win fights
//   based on the current game state.
//
// HOW NAIVE BAYES WORKS (beginner explanation):
//   1. We track how often each action leads to a WIN.
//   2. For each feature (HP%, enemy HP%, level) we calculate
//      P(win | action) = probability of winning given the action.
//   3. The action with the highest probability is recommended.
//
//   Example: If the player used "Heal" 20 times when their HP
//   was below 30%, and won 15 of those times, then:
//   P(win | Heal, lowHP) = 15/20 = 0.75  (75% win rate)
//
// FEATURES USED:
//   - PlayerHpBucket : "Low" (<30%), "Mid" (30-70%), "High" (>70%)
//   - EnemyHpBucket  : "Low", "Mid", "High"  (same thresholds)
//   - PlayerLevel    : 1-5, 6-10, 11+
// ============================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonQuest.ML
{
    public class ActionPredictor
    {
        // ---- Available Actions ----
        public static readonly string[] Actions =
            { "Basic Attack", "Special Attack", "Heal", "Flee" };

        // ---- Training Data Storage ----
        // Key: "action|playerHpBucket|enemyHpBucket|levelBucket"
        // Value: [totalCount, winCount]
        private Dictionary<string, int[]> _trainingData = new Dictionary<string, int[]>();

        // Total times each action was recorded (for prior probability)
        private Dictionary<string, int> _actionCounts = new Dictionary<string, int>();

        // ---- Constructor ----
        public ActionPredictor()
        {
            // Pre-seed with some reasonable starting data so the model
            // gives sensible suggestions even before the player has
            // played enough to generate real training data.
            // This is called "Laplace Smoothing" -- it prevents divide-by-zero
            // and gives new players reasonable advice from day one.
            SeedInitialData();
        }

        // ============================================================
        // SeedInitialData
        // Provides the model with domain knowledge as a starting point.
        // Think of it as a "smart default" before real play data exists.
        // ============================================================
        private void SeedInitialData()
        {
            // Format: RecordOutcome(action, playerHp%, enemyHp%, level, didWin)
            // --- Seed: Heal is great when player HP is very low ---
            for (int i = 0; i < 15; i++) RecordOutcome("Heal",           0.20, 0.80, 1, true);
            for (int i = 0; i < 5;  i++) RecordOutcome("Basic Attack",   0.20, 0.80, 1, false);
            for (int i = 0; i < 5;  i++) RecordOutcome("Special Attack", 0.20, 0.80, 1, false);

            // --- Seed: Attack works well at full HP ---
            for (int i = 0; i < 12; i++) RecordOutcome("Basic Attack",   0.90, 0.90, 1, true);
            for (int i = 0; i < 10; i++) RecordOutcome("Special Attack", 0.90, 0.50, 1, true);

            // --- Seed: Flee rarely works well ---
            for (int i = 0; i < 3;  i++) RecordOutcome("Flee", 0.10, 0.90, 1, true);
            for (int i = 0; i < 10; i++) RecordOutcome("Flee", 0.50, 0.50, 1, false);
        }

        // ============================================================
        // RecordOutcome
        // TRAINING: Called after every combat action to update the model.
        // This is online learning -- the model updates in real time.
        //
        // Parameters:
        //   action       - which action was taken ("Heal", etc.)
        //   playerHpPct  - player's HP as a fraction (0.0 to 1.0)
        //   enemyHpPct   - enemy's HP as a fraction
        //   playerLevel  - hero's current level
        //   playerWon    - did the player win the overall battle?
        // ============================================================
        public void RecordOutcome(string action, double playerHpPct,
            double enemyHpPct, int playerLevel, bool playerWon)
        {
            // Convert continuous values to buckets (discretization)
            string playerBucket = GetHpBucket(playerHpPct);
            string enemyBucket  = GetHpBucket(enemyHpPct);
            string levelBucket  = GetLevelBucket(playerLevel);

            // Build the lookup key
            string key = $"{action}|{playerBucket}|{enemyBucket}|{levelBucket}";

            // Initialize array if key doesn't exist yet
            if (!_trainingData.ContainsKey(key))
                _trainingData[key] = new int[] { 0, 0 };

            // _trainingData[key][0] = total times this combination occurred
            // _trainingData[key][1] = times it resulted in a win
            _trainingData[key][0]++;
            if (playerWon)
                _trainingData[key][1]++;

            // Track total action counts for prior probabilities
            if (!_actionCounts.ContainsKey(action))
                _actionCounts[action] = 0;
            _actionCounts[action]++;
        }

        // ============================================================
        // PredictBestAction
        // INFERENCE: Given the current game state, recommends the
        // action most likely to lead to a win.
        //
        // Returns: (bestAction, confidence) tuple
        //   confidence = probability estimate (0.0 to 1.0)
        // ============================================================
        public (string bestAction, double confidence) PredictBestAction(
            double playerHpPct, double enemyHpPct, int playerLevel,
            bool hasHealingPotion)
        {
            string playerBucket = GetHpBucket(playerHpPct);
            string enemyBucket  = GetHpBucket(enemyHpPct);
            string levelBucket  = GetLevelBucket(playerLevel);

            // Evaluate each possible action
            var scores = new Dictionary<string, double>();

            foreach (string action in Actions)
            {
                // Skip Heal if the player has no potions
                if (action == "Heal" && !hasHealingPotion)
                {
                    scores[action] = 0.0;
                    continue;
                }

                string key = $"{action}|{playerBucket}|{enemyBucket}|{levelBucket}";

                double winRate;
                if (_trainingData.ContainsKey(key) && _trainingData[key][0] > 0)
                {
                    int total = _trainingData[key][0];
                    int wins  = _trainingData[key][1];

                    // Laplace smoothing: add 1 to numerator and 2 to denominator
                    // This prevents 0% or 100% probabilities from too little data
                    winRate = (wins + 1.0) / (total + 2.0);
                }
                else
                {
                    // No data for this combination -- use a neutral 50%
                    winRate = 0.50;
                }

                scores[action] = winRate;
            }

            // Find the action with the highest predicted win rate
            string bestAction = scores.OrderByDescending(kv => kv.Value).First().Key;
            double confidence = scores[bestAction];

            return (bestAction, confidence);
        }

        // ============================================================
        // GetActionStats
        // Returns a summary of win rates for each action.
        // Used by the Stats form to build the bar chart.
        // ============================================================
        public List<(string action, double winRate, int sampleCount)> GetActionStats()
        {
            var stats = new List<(string, double, int)>();

            foreach (string action in Actions)
            {
                int totalWins  = 0;
                int totalGames = 0;

                // Sum up all data for this action regardless of bucket
                foreach (var entry in _trainingData)
                {
                    if (entry.Key.StartsWith(action + "|"))
                    {
                        totalGames += entry.Value[0];
                        totalWins  += entry.Value[1];
                    }
                }

                double winRate = totalGames > 0
                    ? (double)totalWins / totalGames
                    : 0.50;

                stats.Add((action, winRate, totalGames));
            }

            return stats;
        }

        // ============================================================
        // GetHpBucket
        // Converts a continuous HP percentage to a category.
        // This is called "feature engineering" -- making raw data
        // easier for the model to reason about.
        // ============================================================
        private static string GetHpBucket(double hpPercent)
        {
            if (hpPercent < 0.30) return "Low";   // Below 30% = danger zone
            if (hpPercent < 0.70) return "Mid";   // 30-70% = okay
            return "High";                          // Above 70% = healthy
        }

        // ============================================================
        // GetLevelBucket
        // Converts player level to a tier category.
        // ============================================================
        private static string GetLevelBucket(int level)
        {
            if (level <= 3)  return "Novice";     // Levels 1-3
            if (level <= 7)  return "Apprentice"; // Levels 4-7
            return "Veteran";                      // Level 8+
        }

        // ============================================================
        // GetModelDescription
        // Returns a human-readable explanation of how confident
        // the model is. Used in the UI tooltip.
        // ============================================================
        public string GetModelDescription()
        {
            int totalSamples = _trainingData.Values.Sum(v => v[0]);
            string quality = totalSamples < 20  ? "🔴 Untrained (need more battles)" :
                             totalSamples < 100 ? "🟡 Learning (keep playing!)" :
                                                  "🟢 Well-trained";

            return $"Naive Bayes ML Model | {totalSamples} training samples | {quality}";
        }
    }
}
