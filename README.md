# ⚔️ DungeonQuest — Final Project

## Text-Based RPG with Machine Learning (C# WinForms)

---

## 📋 Assignment Requirements Checklist

| Requirement | Status | Where |
|---|---|---|
| GUI App (WinForms) | ✅ | All 3 forms |
| At least 3 Forms | ✅ | FormMainMenu, FormBattle, FormStats |
| At least 2 Classes | ✅ | Player.cs (+ subclasses), Enemy.cs (+ subclasses) |
| Multiple Objects | ✅ | Warrior, Mage, Rogue, Goblin, Skeleton, Dragon |
| Inheritance | ✅ | Warrior/Mage/Rogue extend Player; Goblin/Skeleton/Dragon extend Enemy |
| Machine Learning | ✅ | Naive Bayes ActionPredictor (ActionPredictor.cs) |
| Database Connectivity | ✅ | SQLite via DatabaseManager.cs — all 3 forms use it |
| Test Performance | ✅ | DungeonQuestTests.cs — 13 unit tests |
| Over-commented code | ✅ | Every method and decision explained |
| Best naming practices | ✅ | PascalCase classes, camelCase locals, _prefixed fields |
| Great UX | ✅ | Dark theme, color-coded combat log, ML advisor panel |

---

## 🛠️ Setup Instructions (Visual Studio 2022)

### Step 1: Open the Project
1. Open Visual Studio 2022
2. File → Open → Project/Solution
3. Navigate to the `DungeonQuest` folder
4. Open `DungeonQuest.csproj`

### Step 2: Install NuGet Package (SQLite)
1. Tools → NuGet Package Manager → Manage NuGet Packages for Solution
2. Click the **Browse** tab
3. Search: `System.Data.SQLite`
4. Install `System.Data.SQLite` (by System.Data.SQLite Team)
5. Click OK to accept

### Step 3: Build and Run
1. Build → Build Solution (Ctrl+Shift+B)
2. Debug → Start Debugging (F5)

---

## 🏗️ Project Structure

```
DungeonQuest/
├── Program.cs                    -- App entry point
├── DungeonQuest.csproj           -- Project file / NuGet refs
│
├── Classes/
│   ├── Player.cs                 -- CLASS #1: Player base + Warrior/Mage/Rogue subclasses
│   ├── Enemy.cs                  -- CLASS #2: Enemy base + Goblin/Skeleton/Dragon subclasses
│   └── GameSession.cs            -- Shared game state passed between forms
│
├── Database/
│   └── DatabaseManager.cs        -- All SQLite database operations
│
├── ML/
│   └── ActionPredictor.cs        -- Naive Bayes ML classifier
│
├── Forms/
│   ├── FormMainMenu.cs           -- FORM #1: Hero creation + saved players
│   ├── FormBattle.cs             -- FORM #2: Main combat gameplay
│   └── FormStats.cs              -- FORM #3: Stats + ML bar chart
│
└── Tests/
    └── DungeonQuestTests.cs      -- 13 unit tests (MSTest)
```

---

## 🎮 How to Play

1. **Main Menu** — Create a new hero (name + class) or load a saved one
2. **Choose a Class:**
   - ⚔️ **Warrior** — High HP/Defense, Shield Bash special. Best for beginners.
   - 🔥 **Mage** — Huge damage, paper-thin HP. Fireball special.
   - 🗡️ **Rogue** — Balanced stats, 30% crit chance, Backstab special.
3. **Battle** — Fight enemies room by room, going deeper into the dungeon
4. **ML Advisor** — The AI tells you the statistically best action each turn
5. **Stats** — View your combat history and ML model accuracy bar chart

---

## 🤖 How the Machine Learning Works

The game uses a **Naive Bayes classifier** to recommend combat actions.

**Features used:**
- Player HP level (Low < 30%, Mid 30–70%, High > 70%)
- Enemy HP level (Low/Mid/High)
- Player level tier (Novice 1–3, Apprentice 4–7, Veteran 8+)

**Training:**
After every battle, the model records:
- Which action was taken
- The game state at the time
- Whether the player ultimately won

**Prediction:**
Before each player turn, the model calculates:
```
P(win | action, state) for each of the 4 actions
```
and recommends the action with the highest estimated win probability.

**The model improves over time** — the more you play, the more accurate it gets!

---

## 🧪 Running the Unit Tests

1. In Visual Studio: **Test → Run All Tests** (or Ctrl+R, A)
2. Tests cover: Player stats, combat mechanics, level-up, ML predictions, enemy factory

**Tests included (13 total):**
- `Warrior_ShouldHaveMoreHpThanMage`
- `Mage_ShouldHaveHigherAttackThanWarrior`
- `Player_TakeDamage_ShouldReduceHp`
- `Player_Heal_ShouldNotExceedMaxHp`
- `Player_IsAlive_ShouldBeFalseAtZeroHp`
- `Player_GainExperience_ShouldLevelUpAt100Xp`
- `Player_SpendGold_ShouldReturnFalseIfNotEnoughGold`
- `Warrior_ShouldBeInstanceOfPlayer`
- `Player_SpecialAttack_ShouldBeStrongerThanBasic`
- `EnemyCreate_Level1_ShouldReturnGoblin`
- `EnemyCreate_Level5_ShouldSometimesReturnDragon`
- `Predictor_ShouldReturnValidAction`
- `Predictor_ShouldNotRecommendHeal_WhenNoPotions`

---

## 📝 What Is Left To Do

*(For the assignment submission comments — copy this to the submission box)*

**Completed so far:**
- All 3 forms are fully built and coded
- Both class hierarchies (Player + Enemy, each with 3 subclasses)
- Full SQLite database with 4 tables
- Naive Bayes ML classifier with seeded training data
- 13 unit tests covering all core behaviors
- Full combat loop with enemy AI

**Still needed before final submission:**
1. Wire up the Visual Studio Designer `.designer.cs` files (the forms use code-only layout currently — need to verify they compile and render correctly in VS)
2. Add a Shop form (spend gold on potions and upgrades) — this would be Form #4 for extra credit
3. Add sound effects using `System.Media.SoundPlayer` for attack and level-up events
4. More unit tests: integration tests that test the database save/load cycle
5. Polish the bar chart animation (timer-based growing bars)
6. Add a high score leaderboard that persists in the database
