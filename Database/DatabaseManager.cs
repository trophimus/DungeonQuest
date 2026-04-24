// ============================================================
// DatabaseManager.cs
// 
// PURPOSE:
//   This class handles ALL database operations using SQLite.
//   It uses the Repository Pattern -- forms never write SQL
//   directly; they always call a method here instead.
//   This keeps database logic in one place and makes the code
//   easier to maintain.
//
// TABLES CREATED:
//   - Players     : Stores hero name, class, level, gold, XP
//   - GameSessions: Logs each play session (start/end time, score)
//   - BattleLog   : Records every combat action taken
//   - MLPredictions: Stores ML model results for reporting
// ============================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;  // Install: NuGet → System.Data.SQLite
using System.IO;

namespace DungeonQuest.Database
{
    // Static class = no need to create an instance; call methods directly.
    public static class DatabaseManager
    {
        // ----- Connection String -----
        // "Data Source" = the file path of our .db file
        // The file lives in the same folder as the .exe
        private static readonly string _dbPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dungeonquest.db");

        private static readonly string _connectionString =
            $"Data Source={_dbPath};Version=3;";

        // ============================================================
        // InitializeDatabase
        // Called once at startup (in Program.cs).
        // Creates all four tables if they do not already exist.
        // "IF NOT EXISTS" means it is safe to call every launch.
        // ============================================================
        public static void InitializeDatabase()
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // ---------- Table: Players ----------
                // Stores the hero the player creates.
                string createPlayers = @"
                    CREATE TABLE IF NOT EXISTS Players (
                        PlayerId    INTEGER PRIMARY KEY AUTOINCREMENT,
                        PlayerName  TEXT    NOT NULL,
                        HeroClass   TEXT    NOT NULL,
                        Level       INTEGER DEFAULT 1,
                        Experience  INTEGER DEFAULT 0,
                        Gold        INTEGER DEFAULT 100,
                        Wins        INTEGER DEFAULT 0,
                        Losses      INTEGER DEFAULT 0,
                        CreatedDate TEXT    DEFAULT CURRENT_TIMESTAMP
                    );";

                // ---------- Table: GameSessions ----------
                // Tracks each individual play session (start/end/score).
                string createSessions = @"
                    CREATE TABLE IF NOT EXISTS GameSessions (
                        SessionId   INTEGER PRIMARY KEY AUTOINCREMENT,
                        PlayerId    INTEGER NOT NULL,
                        StartTime   TEXT    NOT NULL,
                        EndTime     TEXT,
                        TotalScore  INTEGER DEFAULT 0,
                        RoomsCleared INTEGER DEFAULT 0,
                        FOREIGN KEY (PlayerId) REFERENCES Players(PlayerId)
                    );";

                // ---------- Table: BattleLog ----------
                // Records every combat action: what attack was used,
                // damage dealt, and whether the hero survived.
                string createBattleLog = @"
                    CREATE TABLE IF NOT EXISTS BattleLog (
                        BattleId    INTEGER PRIMARY KEY AUTOINCREMENT,
                        SessionId   INTEGER NOT NULL,
                        PlayerId    INTEGER NOT NULL,
                        EnemyName   TEXT    NOT NULL,
                        PlayerHp    INTEGER,
                        EnemyHp     INTEGER,
                        ActionTaken TEXT,
                        DamageDealt INTEGER,
                        PlayerWon   INTEGER,  -- 1 = true, 0 = false (SQLite has no bool)
                        Timestamp   TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (SessionId) REFERENCES GameSessions(SessionId)
                    );";

                // ---------- Table: MLPredictions ----------
                // Stores what the ML model predicted vs. what actually happened.
                // Used to measure model accuracy in the Stats form.
                string createMLTable = @"
                    CREATE TABLE IF NOT EXISTS MLPredictions (
                        PredictionId    INTEGER PRIMARY KEY AUTOINCREMENT,
                        PlayerId        INTEGER NOT NULL,
                        PredictedAction TEXT,
                        ActualAction    TEXT,
                        WasCorrect      INTEGER,  -- 1 = correct prediction, 0 = wrong
                        Confidence      REAL,     -- e.g. 0.87 means 87% confident
                        Timestamp       TEXT DEFAULT CURRENT_TIMESTAMP
                    );";

                // Execute all four CREATE statements
                ExecuteNonQuery(connection, createPlayers);
                ExecuteNonQuery(connection, createSessions);
                ExecuteNonQuery(connection, createBattleLog);
                ExecuteNonQuery(connection, createMLTable);
            }
        }

        // ============================================================
        // Helper: ExecuteNonQuery
        // Runs SQL that does NOT return rows (INSERT, UPDATE, CREATE).
        // ============================================================
        private static void ExecuteNonQuery(SQLiteConnection conn, string sql,
            Dictionary<string, object> parameters = null)
        {
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                // Parameterized queries prevent SQL Injection attacks.
                if (parameters != null)
                {
                    foreach (var param in parameters)
                        cmd.Parameters.AddWithValue(param.Key, param.Value);
                }
                cmd.ExecuteNonQuery();
            }
        }

        // ============================================================
        // SaveNewPlayer
        // Inserts a brand-new hero into the Players table.
        // Returns the auto-generated PlayerId (used throughout the app).
        // ============================================================
        public static int SaveNewPlayer(string playerName, string heroClass)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    INSERT INTO Players (PlayerName, HeroClass)
                    VALUES (@Name, @Class);
                    SELECT last_insert_rowid();";  // Gets the new row's ID

                using (var cmd = new SQLiteCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Name",  playerName);
                    cmd.Parameters.AddWithValue("@Class", heroClass);

                    // ExecuteScalar returns the first cell of the first row.
                    // We cast it to long (SQLite default) then to int.
                    long newId = (long)cmd.ExecuteScalar();
                    return (int)newId;
                }
            }
        }

        // ============================================================
        // GetAllPlayers
        // Returns every saved player as a DataTable.
        // DataTable works seamlessly with DataGridView controls.
        // ============================================================
        public static DataTable GetAllPlayers()
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    SELECT PlayerId,
                           PlayerName  AS 'Name',
                           HeroClass   AS 'Class',
                           Level,
                           Experience  AS 'XP',
                           Gold,
                           Wins,
                           Losses,
                           CreatedDate AS 'Created'
                    FROM   Players
                    ORDER  BY CreatedDate DESC;";

                using (var adapter = new SQLiteDataAdapter(sql, connection))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        // ============================================================
        // UpdatePlayerStats
        // Called after each battle to update XP, gold, wins, losses.
        // ============================================================
        public static void UpdatePlayerStats(int playerId, int xpGained,
            int goldGained, bool wonBattle)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    UPDATE Players
                    SET    Experience = Experience + @XP,
                           Gold       = Gold       + @Gold,
                           Wins       = Wins       + @Win,
                           Losses     = Losses     + @Loss,
                           -- Auto-level up every 100 XP
                           Level      = 1 + ((Experience + @XP) / 100)
                    WHERE  PlayerId   = @Id;";

                var parameters = new Dictionary<string, object>
                {
                    { "@XP",   xpGained },
                    { "@Gold", goldGained },
                    { "@Win",  wonBattle ? 1 : 0 },
                    { "@Loss", wonBattle ? 0 : 1 },
                    { "@Id",   playerId }
                };

                ExecuteNonQuery(connection, sql, parameters);
            }
        }

        // ============================================================
        // StartSession / EndSession
        // Brackets a play session with start and end timestamps.
        // Returns the SessionId so battles can reference it.
        // ============================================================
        public static int StartSession(int playerId)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    INSERT INTO GameSessions (PlayerId, StartTime)
                    VALUES (@PlayerId, @StartTime);
                    SELECT last_insert_rowid();";

                using (var cmd = new SQLiteCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@PlayerId",  playerId);
                    cmd.Parameters.AddWithValue("@StartTime", DateTime.Now.ToString("s"));
                    return (int)(long)cmd.ExecuteScalar();
                }
            }
        }

        public static void EndSession(int sessionId, int totalScore, int roomsCleared)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    UPDATE GameSessions
                    SET    EndTime      = @EndTime,
                           TotalScore   = @Score,
                           RoomsCleared = @Rooms
                    WHERE  SessionId    = @Id;";

                var parameters = new Dictionary<string, object>
                {
                    { "@EndTime", DateTime.Now.ToString("s") },
                    { "@Score",   totalScore },
                    { "@Rooms",   roomsCleared },
                    { "@Id",      sessionId }
                };

                ExecuteNonQuery(connection, sql, parameters);
            }
        }

        // ============================================================
        // LogBattle
        // Saves one combat result to BattleLog.
        // ============================================================
        public static void LogBattle(int sessionId, int playerId,
            string enemyName, int playerHp, int enemyHp,
            string action, int damage, bool playerWon)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    INSERT INTO BattleLog
                        (SessionId, PlayerId, EnemyName, PlayerHp, EnemyHp,
                         ActionTaken, DamageDealt, PlayerWon)
                    VALUES
                        (@SessionId, @PlayerId, @Enemy, @PHp, @EHp,
                         @Action, @Damage, @Won);";

                var parameters = new Dictionary<string, object>
                {
                    { "@SessionId", sessionId },
                    { "@PlayerId",  playerId },
                    { "@Enemy",     enemyName },
                    { "@PHp",       playerHp },
                    { "@EHp",       enemyHp },
                    { "@Action",    action },
                    { "@Damage",    damage },
                    { "@Won",       playerWon ? 1 : 0 }
                };

                ExecuteNonQuery(connection, sql, parameters);
            }
        }

        // ============================================================
        // SaveMLPrediction
        // Saves one ML prediction result for accuracy tracking.
        // ============================================================
        public static void SaveMLPrediction(int playerId, string predicted,
            string actual, double confidence)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // Was the model's prediction correct?
                bool correct = predicted == actual;

                string sql = @"
                    INSERT INTO MLPredictions
                        (PlayerId, PredictedAction, ActualAction, WasCorrect, Confidence)
                    VALUES
                        (@PlayerId, @Predicted, @Actual, @Correct, @Confidence);";

                var parameters = new Dictionary<string, object>
                {
                    { "@PlayerId",   playerId },
                    { "@Predicted",  predicted },
                    { "@Actual",     actual },
                    { "@Correct",    correct ? 1 : 0 },
                    { "@Confidence", confidence }
                };

                ExecuteNonQuery(connection, sql, parameters);
            }
        }

        // ============================================================
        // GetBattleStats
        // Returns battle counts grouped by action type.
        // Used by the Stats form to build the bar chart.
        // ============================================================
        public static DataTable GetBattleStats(int playerId)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    SELECT ActionTaken   AS 'Action',
                           COUNT(*)      AS 'TimesUsed',
                           SUM(DamageDealt) AS 'TotalDamage',
                           SUM(PlayerWon)   AS 'Wins'
                    FROM   BattleLog
                    WHERE  PlayerId = @PlayerId
                    GROUP  BY ActionTaken
                    ORDER  BY TimesUsed DESC;";

                using (var cmd = new SQLiteCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@PlayerId", playerId);
                    using (var adapter = new SQLiteDataAdapter(cmd))
                    {
                        var table = new DataTable();
                        adapter.Fill(table);
                        return table;
                    }
                }
            }
        }

        // ============================================================
        // GetMLAccuracy
        // Returns the percentage of correct ML predictions.
        // ============================================================
        public static double GetMLAccuracy(int playerId)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string sql = @"
                    SELECT CAST(SUM(WasCorrect) AS REAL) / COUNT(*) * 100.0
                    FROM   MLPredictions
                    WHERE  PlayerId = @PlayerId;";

                using (var cmd = new SQLiteCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@PlayerId", playerId);
                    var result = cmd.ExecuteScalar();

                    // If no predictions yet, return 0
                    return result == DBNull.Value ? 0.0 : Convert.ToDouble(result);
                }
            }
        }
    }
}
