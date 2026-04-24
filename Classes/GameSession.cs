// ============================================================
// GameSession.cs
//
// PURPOSE:
//   Acts as a "shared memory" container passed between forms.
//   When the player starts a new game, a GameSession is created
//   and passed to each form so they all share the same player,
//   enemy, score, and ML model instance.
//
// WHY THIS MATTERS:
//   WinForms doesn't automatically share data between forms.
//   Rather than using global static variables (bad practice),
//   we pass a single GameSession object between forms.
//   This is called the "Parameter Object" design pattern.
// ============================================================

using System;
using DungeonQuest.Classes;
using DungeonQuest.ML;

namespace DungeonQuest
{
    public class GameSession
    {
        // ---- The Active Player ----
        // Set when the player creates or loads a hero.
        public Player ActivePlayer { get; set; }

        // ---- Database Session ID ----
        // Returned by DatabaseManager.StartSession() so we can log battles.
        public int SessionId { get; set; }

        // ---- Game Progress ----
        public int DungeonLevel    { get; set; } = 1;   // Current floor
        public int RoomsCleared    { get; set; } = 0;   // Rooms beaten
        public int TotalScore      { get; set; } = 0;   // Running score
        public int HealingPotions  { get; set; } = 3;   // Starting potions

        // ---- ML Model ----
        // One predictor instance shared for the whole session so it
        // accumulates training data across multiple battles.
        public ActionPredictor Predictor { get; set; } = new ActionPredictor();

        // ---- Session Timing ----
        public DateTime StartTime { get; set; } = DateTime.Now;

        // ============================================================
        // Constructor
        // Creates a session with a specific player.
        // ============================================================
        public GameSession(Player player, int sessionId)
        {
            ActivePlayer = player;
            SessionId    = sessionId;
        }

        // ============================================================
        // AddScore
        // Adds points based on what happened.
        // ============================================================
        public void AddScore(int basePoints)
        {
            // Bonus multiplier based on dungeon level
            int multiplier = Math.Max(1, DungeonLevel);
            TotalScore += basePoints * multiplier;
        }

        // ============================================================
        // AdvanceDungeon
        // Called when the player clears a room and moves to the next.
        // ============================================================
        public void AdvanceDungeon()
        {
            RoomsCleared++;
            // Every 3 rooms = descend one level deeper
            DungeonLevel = 1 + (RoomsCleared / 3);
        }
    }
}
