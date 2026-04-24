// ============================================================
// Enemy.cs  (CLASS #2)
//
// PURPOSE:
//   Represents dungeon monsters the player fights.
//   Uses inheritance just like Player.cs:
//     Enemy (base)
//       ├── Goblin      (weak, fast, early game)
//       ├── Skeleton    (medium, mid game)
//       ├── Dragon      (boss-level, end game)
//
// KEY CONCEPTS:
//   - Factory Method Pattern: Enemy.Create() picks the right
//     enemy type based on dungeon level -- forms just call
//     Enemy.Create(level) and get back the right enemy.
//   - Polymorphism: Attack() and SpecialAttack() behave
//     differently for each enemy type.
// ============================================================

using System;

namespace DungeonQuest.Classes
{
    // ----- BASE CLASS: Enemy -----
    public class Enemy
    {
        // ---- Properties ----
        public string Name        { get; protected set; }
        public string EnemyType   { get; protected set; }
        public int    CurrentHp   { get; protected set; }
        public int    MaxHp       { get; protected set; }
        public int    AttackPower { get; protected set; }
        public int    Defense     { get; protected set; }
        public int    XpReward    { get; protected set; }   // XP given to player on defeat
        public int    GoldReward  { get; protected set; }   // Gold given on defeat
        public string Emoji       { get; protected set; }   // Visual flavor

        // Random number generator shared by all enemies
        protected static readonly Random Rng = new Random();

        // ---- Constructor ----
        public Enemy(string name, string type, int maxHp, int attack,
                     int defense, int xpReward, int goldReward, string emoji)
        {
            Name        = name;
            EnemyType   = type;
            MaxHp       = maxHp;
            CurrentHp   = maxHp;
            AttackPower = attack;
            Defense     = defense;
            XpReward    = xpReward;
            GoldReward  = goldReward;
            Emoji       = emoji;
        }

        // ============================================================
        // IsAlive - same pattern as Player.IsAlive
        // ============================================================
        public bool IsAlive => CurrentHp > 0;

        // ============================================================
        // TakeDamage
        // Mirrors Player.TakeDamage() -- applies defense reduction.
        // ============================================================
        public int TakeDamage(int incomingDamage)
        {
            int actualDamage = Math.Max(1, incomingDamage - Defense);
            CurrentHp = Math.Max(0, CurrentHp - actualDamage);
            return actualDamage;
        }

        // ============================================================
        // Attack (virtual)
        // Base enemy attack -- simple random damage.
        // ============================================================
        public virtual int Attack()
        {
            return AttackPower + Rng.Next(-2, 3);
        }

        // ============================================================
        // SpecialAttack (virtual)
        // Overridden by each subclass for unique abilities.
        // ============================================================
        public virtual int SpecialAttack()
        {
            return (int)(AttackPower * 1.5);
        }

        // ============================================================
        // GetSpecialName (virtual)
        // Returns the display name of the enemy's special move.
        // ============================================================
        public virtual string GetSpecialName()
        {
            return "Power Strike";
        }

        // ============================================================
        // ShouldUseSpecial
        // Simple AI decision: use special if HP is below 40%
        // OR randomly 20% of the time.
        // The ML model will eventually replace this logic.
        // ============================================================
        public virtual bool ShouldUseSpecial()
        {
            double hpPercent = (double)CurrentHp / MaxHp;
            return hpPercent < 0.40 || Rng.NextDouble() < 0.20;
        }

        // ============================================================
        // FACTORY METHOD: Create
        // Picks and returns the right enemy subclass for the dungeon level.
        // Calling code stays simple:  Enemy enemy = Enemy.Create(3);
        // ============================================================
        public static Enemy Create(int dungeonLevel)
        {
            // Higher dungeon levels introduce stronger enemies
            if (dungeonLevel >= 5)
            {
                // 50% boss, 50% dragon for high levels
                return Rng.NextDouble() < 0.50
                    ? (Enemy)new Dragon(dungeonLevel)
                    : new Skeleton(dungeonLevel);
            }
            else if (dungeonLevel >= 3)
            {
                return Rng.NextDouble() < 0.60
                    ? (Enemy)new Skeleton(dungeonLevel)
                    : new Goblin(dungeonLevel);
            }
            else
            {
                return new Goblin(dungeonLevel);
            }
        }

        // ============================================================
        // GetHpBar
        // Returns a visual HP bar like:  [████████░░] 80%
        // Used in the battle form to show enemy health.
        // ============================================================
        public string GetHpBar(int barLength = 10)
        {
            double ratio = (double)CurrentHp / MaxHp;
            int filled  = (int)(ratio * barLength);
            int empty   = barLength - filled;

            string bar = new string('█', filled) + new string('░', empty);
            int percent = (int)(ratio * 100);
            return $"[{bar}] {percent}%";
        }

        public override string ToString()
        {
            return $"{Emoji} {Name} | HP: {CurrentHp}/{MaxHp}";
        }
    }

    // ============================================================
    // SUBCLASS #1: Goblin
    // Weak enemy for early dungeon levels.
    // Fast (attacks multiple times per turn concept) but low HP.
    // ============================================================
    public class Goblin : Enemy
    {
        public Goblin(int dungeonLevel = 1)
            : base(
                name:       "Goblin",
                type:       "Goblin",
                maxHp:      30 + (dungeonLevel * 5),
                attack:     6  + (dungeonLevel * 2),
                defense:    2,
                xpReward:   15 + (dungeonLevel * 3),
                goldReward: 10 + Rng.Next(1, 11),
                emoji:      "👺")
        { }

        // Goblins scratch randomly -- very unpredictable low damage
        public override int Attack()
        {
            return AttackPower + Rng.Next(-4, 8);  // High variance
        }

        public override int SpecialAttack()
        {
            // Frenzy: rapid attacks = base * 1.8 but still chaotic
            return (int)(AttackPower * 1.8) + Rng.Next(0, 5);
        }

        public override string GetSpecialName() => "👺 Goblin Frenzy";
    }

    // ============================================================
    // SUBCLASS #2: Skeleton
    // Mid-tier enemy. Decent HP and attack, tanky defense.
    // ============================================================
    public class Skeleton : Enemy
    {
        public Skeleton(int dungeonLevel = 3)
            : base(
                name:       "Skeleton",
                type:       "Skeleton",
                maxHp:      50 + (dungeonLevel * 8),
                attack:     10 + (dungeonLevel * 3),
                defense:    5  + dungeonLevel,
                xpReward:   25 + (dungeonLevel * 5),
                goldReward: 20 + Rng.Next(5, 16),
                emoji:      "💀")
        { }

        public override int SpecialAttack()
        {
            // Bone Crush: slow but heavy
            return (int)(AttackPower * 2.0) + Rng.Next(0, 8);
        }

        public override string GetSpecialName() => "💀 Bone Crush";

        // Skeletons use specials more aggressively (they don't feel pain)
        public override bool ShouldUseSpecial()
        {
            return Rng.NextDouble() < 0.35;  // 35% chance every turn
        }
    }

    // ============================================================
    // SUBCLASS #3: Dragon
    // Boss-level enemy. Enormous HP, frightening attack, some defense.
    // ============================================================
    public class Dragon : Enemy
    {
        // Dragon tracks if fire breath is on cooldown
        private int _breathCooldown = 0;

        public Dragon(int dungeonLevel = 5)
            : base(
                name:       "Ancient Dragon",
                type:       "Dragon",
                maxHp:      150 + (dungeonLevel * 20),
                attack:     20  + (dungeonLevel * 4),
                defense:    8   + dungeonLevel,
                xpReward:   80  + (dungeonLevel * 10),
                goldReward: 80  + Rng.Next(20, 51),
                emoji:      "🐉")
        { }

        public override int Attack()
        {
            // Dragon's basic attack has massive variance
            return AttackPower + Rng.Next(-5, 10);
        }

        public override int SpecialAttack()
        {
            // Fire Breath: devastating but then goes on a 2-turn cooldown
            _breathCooldown = 2;
            return (int)(AttackPower * 3.0) + Rng.Next(5, 20);
        }

        public override string GetSpecialName() => "🔥 Fire Breath";

        // Dragon uses special unless on cooldown
        public override bool ShouldUseSpecial()
        {
            if (_breathCooldown > 0)
            {
                _breathCooldown--;  // Count down the cooldown each turn
                return false;
            }
            // Use fire breath if HP is low OR 25% chance
            double hpPercent = (double)CurrentHp / MaxHp;
            return hpPercent < 0.50 || Rng.NextDouble() < 0.25;
        }
    }
}
