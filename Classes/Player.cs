// ============================================================
// Player.cs  (CLASS #1)
//
// PURPOSE:
//   Represents the player's hero. This is a plain C# class
//   that holds data (fields/properties) and behavior (methods).
//
// OOP CONCEPTS DEMONSTRATED:
//   - Encapsulation  : private fields exposed through properties
//   - Inheritance    : Warrior, Mage, Rogue all extend Player
//   - Polymorphism   : SpecialAttack() overridden in each subclass
//   - Constructors   : Sets up the hero with starting stats
// ============================================================

using System;

namespace DungeonQuest.Classes
{
    // ----- BASE CLASS: Player -----
    // 'virtual' on SpecialAttack means subclasses CAN override it.
    public class Player
    {
        // ---- Properties (public read, private set) ----
        // The outside world can READ these, but only THIS class can WRITE them.
        public int    PlayerId    { get; private set; }
        public string PlayerName  { get; private set; }
        public string HeroClass   { get; private set; }
        public int    Level       { get; private set; }
        public int    Experience  { get; private set; }
        public int    Gold        { get; private set; }

        // Current and max HP can change during combat
        public int    CurrentHp   { get; protected set; }  // protected = subclasses can write
        public int    MaxHp       { get; protected set; }

        // Base attack damage (subclasses may modify this)
        public int    AttackPower { get; protected set; }
        public int    Defense     { get; protected set; }

        // Win/loss record
        public int    Wins        { get; private set; }
        public int    Losses      { get; private set; }

        // ---- Constructor ----
        // Called with 'new Player(...)'.  Sets all starting values.
        public Player(int playerId, string playerName, string heroClass,
                      int level = 1, int xp = 0, int gold = 100,
                      int wins = 0, int losses = 0)
        {
            PlayerId   = playerId;
            PlayerName = playerName;
            HeroClass  = heroClass;
            Level      = level;
            Experience = xp;
            Gold       = gold;
            Wins       = wins;
            Losses     = losses;

            // Default stats -- subclasses will call base() then override these
            MaxHp       = 80 + (level * 10);
            CurrentHp   = MaxHp;
            AttackPower = 10 + (level * 2);
            Defense     = 5  + level;
        }

        // ============================================================
        // TakeDamage
        // Reduces HP after enemy attacks. Defense absorbs some damage.
        // Returns the actual damage taken (after defense reduction).
        // ============================================================
        public int TakeDamage(int incomingDamage)
        {
            // Defense reduces damage, but never below 1
            int actualDamage = Math.Max(1, incomingDamage - Defense);
            CurrentHp = Math.Max(0, CurrentHp - actualDamage);
            return actualDamage;
        }

        // ============================================================
        // Heal
        // Restores HP, but never beyond MaxHp.
        // ============================================================
        public void Heal(int amount)
        {
            CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
        }

        // ============================================================
        // IsAlive
        // Simple check -- used to see if a battle should continue.
        // ============================================================
        public bool IsAlive => CurrentHp > 0;

        // ============================================================
        // BasicAttack
        // Every hero can do a basic attack.
        // Adds a small random range (±3) so combat isn't perfectly predictable.
        // ============================================================
        public int BasicAttack()
        {
            var rng = new Random();
            // Random range: AttackPower - 3 to AttackPower + 3
            return AttackPower + rng.Next(-3, 4);
        }

        // ============================================================
        // SpecialAttack (virtual)
        // Base version -- subclasses MUST override this.
        // 'virtual' means "subclasses are allowed to replace this."
        // ============================================================
        public virtual int SpecialAttack()
        {
            // Default special = just a slightly stronger basic attack
            return (int)(AttackPower * 1.5);
        }

        // ============================================================
        // GetSpecialName (virtual)
        // Returns the display name of the hero's special move.
        // Overridden by each subclass to show the right move name.
        // ============================================================
        public virtual string GetSpecialName()
        {
            return "Power Strike";
        }

        // ============================================================
        // GainExperience
        // Adds XP and handles leveling up.
        // ============================================================
        public string GainExperience(int amount)
        {
            Experience += amount;
            int newLevel = 1 + (Experience / 100);

            if (newLevel > Level)
            {
                Level = newLevel;
                // Recalculate stats on level-up
                MaxHp       = 80 + (Level * 10);
                CurrentHp   = MaxHp;  // Full heal on level up!
                AttackPower = 10 + (Level * 2);
                Defense     = 5  + Level;
                return $"🎉 LEVEL UP! You are now Level {Level}!";
            }

            return $"+{amount} XP  ({Experience}/{ (Level * 100)} to next level)";
        }

        // ============================================================
        // GainGold / SpendGold
        // ============================================================
        public void GainGold(int amount)
        {
            Gold += amount;
        }

        public bool SpendGold(int amount)
        {
            if (Gold >= amount)
            {
                Gold -= amount;
                return true;   // Purchase successful
            }
            return false;      // Not enough gold
        }

        // ============================================================
        // RecordWin / RecordLoss
        // Updates win/loss counters.
        // ============================================================
        public void RecordWin()  { Wins++;   }
        public void RecordLoss() { Losses++; }

        // ============================================================
        // ToString override
        // Makes Console.WriteLine(player) show useful info.
        // ============================================================
        public override string ToString()
        {
            return $"{PlayerName} the {HeroClass} | Lvl {Level} | " +
                   $"HP: {CurrentHp}/{MaxHp} | Gold: {Gold}";
        }
    }

    // ============================================================
    // SUBCLASS #1: Warrior
    // Inherits from Player.  High HP and defense, moderate attack.
    // ": Player" means Warrior IS-A Player (inheritance).
    // ============================================================
    public class Warrior : Player
    {
        // ---- Constructor calls the parent constructor with 'base()' ----
        public Warrior(int playerId, string playerName,
                       int level = 1, int xp = 0, int gold = 100,
                       int wins = 0, int losses = 0)
            : base(playerId, playerName, "Warrior", level, xp, gold, wins, losses)
        {
            // Warriors have MORE HP and DEFENSE but LESS attack power
            MaxHp       = 120 + (level * 15);  // Tanks can take hits
            CurrentHp   = MaxHp;
            AttackPower = 8  + (level * 2);    // Slightly weaker attack
            Defense     = 10 + (level * 2);    // Much better defense
        }

        // 'override' replaces the base class virtual method
        public override int SpecialAttack()
        {
            // Shield Bash: guaranteed heavy hit + small bonus for defense stat
            var rng = new Random();
            return AttackPower * 2 + Defense / 2 + rng.Next(0, 6);
        }

        public override string GetSpecialName() => "⚔️ Shield Bash";
    }

    // ============================================================
    // SUBCLASS #2: Mage
    // Glass cannon -- low HP but very high magic damage.
    // ============================================================
    public class Mage : Player
    {
        public Mage(int playerId, string playerName,
                    int level = 1, int xp = 0, int gold = 100,
                    int wins = 0, int losses = 0)
            : base(playerId, playerName, "Mage", level, xp, gold, wins, losses)
        {
            MaxHp       = 60  + (level * 8);   // Squishy!
            CurrentHp   = MaxHp;
            AttackPower = 18  + (level * 4);   // Very high magic damage
            Defense     = 3   + level;          // Paper thin defense
        }

        public override int SpecialAttack()
        {
            // Fireball: massive damage but some randomness ("wild magic")
            var rng = new Random();
            return (int)(AttackPower * 2.5) + rng.Next(-5, 16);
        }

        public override string GetSpecialName() => "🔥 Fireball";
    }

    // ============================================================
    // SUBCLASS #3: Rogue
    // Balanced -- relies on critical hits and evasion.
    // ============================================================
    public class Rogue : Player
    {
        // Rogue has a chance for a critical strike (double damage)
        private static readonly Random _rng = new Random();
        private const double CritChance = 0.30;   // 30% crit chance

        public Rogue(int playerId, string playerName,
                     int level = 1, int xp = 0, int gold = 100,
                     int wins = 0, int losses = 0)
            : base(playerId, playerName, "Rogue", level, xp, gold, wins, losses)
        {
            MaxHp       = 70  + (level * 10);
            CurrentHp   = MaxHp;
            AttackPower = 13  + (level * 3);
            Defense     = 6   + level;
        }

        // Override BasicAttack to add crit chance
        public new int BasicAttack()
        {
            int baseDamage = AttackPower + _rng.Next(-3, 4);
            // Critical hit = double damage!
            if (_rng.NextDouble() < CritChance)
                return baseDamage * 2;
            return baseDamage;
        }

        public override int SpecialAttack()
        {
            // Backstab: always critical + poison bonus
            return (int)(AttackPower * 2.2) + _rng.Next(5, 15);
        }

        public override string GetSpecialName() => "🗡️ Backstab";
    }
}
