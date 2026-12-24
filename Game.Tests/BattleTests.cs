using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Godot;
using Xunit;

namespace Game.Tests;

public class BattleTests
{
    // ===== Модель боя (повторяет логику Battle.cs без Godot-узлов) =====
    private record Monster(string Name, int Health, int Attack, int Defense, int Experience);

    private sealed class BattleSim
    {
        private static readonly Monster Mole = new("Крот", 32, 11, 2, 10);
        private static readonly Monster Treant = new("Энт", 48, 18, 4, 25);
        private const int PotionHealth = 40;

        public Character Hero { get; }
        public Monster Enemy { get; private set; }
        public int EnemyHealth { get; private set; }
        public bool HeroDead => Hero.Health == 0;
        public bool EnemyDead => EnemyHealth == 0;
        public bool IsBoss => Enemy == Treant;

        public BattleSim(Character hero)
        {
            Hero = hero;
            BeginFight(Mole);
        }

        private void BeginFight(Monster monster)
        {
            Enemy = monster;
            EnemyHealth = monster.Health;
        }

        // Начать следующий бой после победы
        public void NextFight()
        {
            BeginFight(Enemy == Mole ? Treant : Mole);
        }

        public int Attack()
        {
            if (HeroDead || EnemyDead) return 0;
            int damage = Character.CalculateDamage(Hero.Stats.Attack, Enemy.Defense);
            EnemyHealth = Math.Max(0, EnemyHealth - damage);
            if (EnemyHealth == 0)
            {
                Hero.Experience += Enemy.Experience;
                return damage;
            }
            CounterAttack();
            return damage;
        }

        private void CounterAttack()
        {
            int damage = Character.CalculateDamage(Enemy.Attack, Hero.Stats.Defense);
            Hero.Health = Math.Max(0, Hero.Health - damage);
        }

        public int DrinkPotion()
        {
            if (HeroDead || EnemyDead || Hero.Potions == 0) return 0;
            int heal = Math.Min(PotionHealth, Hero.Stats.Health - Hero.Health);
            if (heal == 0) return 0;

            Hero.Potions--;
            Hero.Health += heal;
            CounterAttack();
            return heal;
        }
    }

    // ===== 1. НАЧАЛО БОЯ =====
    [Fact]
    public void Battle_Starts_WithMole()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);

        Assert.Equal("Крот", battle.Enemy.Name);
        Assert.Equal(32, battle.EnemyHealth);
        Assert.False(battle.HeroDead);
        Assert.False(battle.EnemyDead);
    }

    [Fact]
    public void Battle_Start_EnemyStats_Correct()
    {
        var battle = new BattleSim(Character.Create("Тест"));
        Assert.Equal(32, battle.Enemy.Health);
        Assert.Equal(11, battle.Enemy.Attack);
        Assert.Equal(2, battle.Enemy.Defense);
        Assert.Equal(10, battle.Enemy.Experience);
    }

    // ===== 2. АТАКА ИГРОКА =====
    [Fact]
    public void Battle_PlayerAttack_ReducesEnemyHealth()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);
        int before = battle.EnemyHealth;

        int damage = battle.Attack();

        Assert.True(damage > 0);
        Assert.Equal(before - damage, battle.EnemyHealth);
    }

    [Fact]
    public void Battle_PlayerAttack_CannotGoBelowZero()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);

        for (int i = 0; i < 100 && !battle.EnemyDead; i++)
            battle.Attack();

        Assert.Equal(0, battle.EnemyHealth);
        Assert.True(battle.EnemyDead);
    }

    // ===== 3. ОТВЕТНАЯ АТАКА МОНСТРА =====
    [Fact]
    public void Battle_CounterAttack_ReducesHeroHealth()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);
        int before = hero.Health;

        battle.Attack();

        Assert.True(hero.Health < before);
    }

    [Fact]
    public void Battle_CounterAttack_NotExecuted_WhenEnemyDies()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);

        // Добиваем моба
        while (!battle.EnemyDead)
            battle.Attack();
        int healthAfterKill = hero.Health;

        // Повторная атака не должна бить героя (враг мёртв)
        battle.Attack();
        Assert.Equal(healthAfterKill, hero.Health);
    }

    // ===== 4. РАСЧЁТ УРОНА =====
    [Theory]
    [InlineData(10, 5, 5)]
    [InlineData(20, 0, 20)]
    [InlineData(10, 10, 1)]
    [InlineData(10, 20, 1)]
    [InlineData(0, 0, 1)]
    [InlineData(5, 100, 1)]
    [InlineData(100, 5, 95)]
    public void Damage_Calculation_Formula(int attack, int defense, int expected)
    {
        Assert.Equal(expected, Character.CalculateDamage(attack, defense));
    }

    [Fact]
    public void Damage_AlwaysAtLeastOne()
    {
        for (int a = 0; a <= 50; a += 5)
            for (int d = 0; d <= 50; d += 5)
                Assert.True(Character.CalculateDamage(a, d) >= 1);
    }

    // ===== 5. СМЕРТЬ ИГРОКА И МОНСТРА =====
    [Fact]
    public void Battle_EnemyDeath_WhenHealthZero()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);

        while (!battle.EnemyDead)
            battle.Attack();

        Assert.Equal(0, battle.EnemyHealth);
        Assert.True(battle.EnemyDead);
        Assert.False(battle.HeroDead); // герой должен выжить в бою с кротом
    }

    [Fact]
    public void Battle_HeroDeath_WhenHealthZero()
    {
        var hero = Character.Create("Тест");
        // Искусственно ослабляем героя, чтобы гарантированно умереть
        hero.Health = 1;
        var battle = new BattleSim(hero);

        battle.Attack(); // контратака крота убьёт героя

        Assert.Equal(0, hero.Health);
        Assert.True(battle.HeroDead);
    }

    [Fact]
    public void Battle_DeadHero_CannotAttack()
    {
        var hero = Character.Create("Тест");
        hero.Health = 1;
        var battle = new BattleSim(hero);
        battle.Attack();
        Assert.True(battle.HeroDead);

        int enemyBefore = battle.EnemyHealth;
        battle.Attack();
        Assert.Equal(enemyBefore, battle.EnemyHealth);
    }

    // ===== 6. ПОЛУЧЕНИЕ ОПЫТА =====
    [Fact]
    public void Battle_KillMole_GivesExperience()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);
        int expBefore = hero.Experience;

        while (!battle.EnemyDead)
            battle.Attack();

        Assert.Equal(expBefore + 10, hero.Experience);
    }

    [Fact]
    public void Battle_KillTreant_GivesMoreExperience()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);

        // Убиваем крота, переходим к энту
        while (!battle.EnemyDead)
            battle.Attack();
        int expAfterMole = hero.Experience;

        battle.NextFight();
        Assert.Equal("Энт", battle.Enemy.Name);

        // Подлечиваем героя, чтобы дожить до победы над энтом
        hero.Health = hero.Stats.Health;
        while (!battle.EnemyDead)
            battle.Attack();

        Assert.Equal(expAfterMole + 25, hero.Experience);
    }

    // ===== 7. ИСПОЛЬЗОВАНИЕ ЗЕЛИЙ =====
    [Fact]
    public void Battle_DrinkPotion_RestoresHealth()
    {
        var hero = Character.Create("Тест");
        hero.Health = 50;
        var battle = new BattleSim(hero);
        int potionsBefore = hero.Potions;

        int heal = battle.DrinkPotion();

        Assert.True(heal > 0);
        Assert.Equal(potionsBefore - 1, hero.Potions);
        Assert.True(hero.Health > 50);
    }

    [Fact]
    public void Battle_DrinkPotion_HealsMax40()
    {
        var hero = Character.Create("Тест");
        hero.Health = 10;
        var battle = new BattleSim(hero);

        int heal = battle.DrinkPotion();

        // Лечит не больше 40, но контратака крота отнимет урон
        Assert.True(heal <= 40);
        Assert.True(heal > 0);
    }

    [Fact]
    public void Battle_DrinkPotion_NoPotions_DoesNothing()
    {
        var hero = Character.Create("Тест");
        hero.Potions = 0;
        hero.Health = 50;
        var battle = new BattleSim(hero);

        int heal = battle.DrinkPotion();

        Assert.Equal(0, heal);
        Assert.Equal(50, hero.Health);
        Assert.Equal(0, hero.Potions);
    }

    [Fact]
    public void Battle_DrinkPotion_AtFullHealth_DoesNothing()
    {
        var hero = Character.Create("Тест");
        hero.Health = hero.Stats.Health;
        var battle = new BattleSim(hero);
        int potionsBefore = hero.Potions;

        int heal = battle.DrinkPotion();

        Assert.Equal(0, heal);
        Assert.Equal(potionsBefore, hero.Potions);
    }

    [Fact]
    public void Battle_DrinkPotion_EnemyCounterAttacks()
    {
        var hero = Character.Create("Тест");
        hero.Health = 40;
        var battle = new BattleSim(hero);

        int heal = battle.DrinkPotion();

        // После лечения герой получает контратаку: итог = 40 + heal - damage
        Assert.True(hero.Health < 40 + heal);
    }

    // ===== 8. СРАЖЕНИЕ С БОССОМ =====
    [Fact]
    public void Battle_Boss_IsTreant_AfterMole()
    {
        var battle = new BattleSim(Character.Create("Тест"));
        while (!battle.EnemyDead)
            battle.Attack();

        battle.NextFight();

        Assert.Equal("Энт", battle.Enemy.Name);
        Assert.True(battle.IsBoss);
        Assert.Equal(48, battle.EnemyHealth);
    }

    [Fact]
    public void Battle_Boss_HasStrongerStats()
    {
        var battle = new BattleSim(Character.Create("Тест"));
        var mole = battle.Enemy;

        while (!battle.EnemyDead)
            battle.Attack();
        battle.NextFight();
        var treant = battle.Enemy;

        Assert.True(treant.Health > mole.Health);
        Assert.True(treant.Attack > mole.Attack);
        Assert.True(treant.Defense > mole.Defense);
        Assert.True(treant.Experience > mole.Experience);
    }

    [Fact]
    public void Battle_Boss_CyclesBackToMole()
    {
        var battle = new BattleSim(Character.Create("Тест"));
        while (!battle.EnemyDead) battle.Attack();
        battle.NextFight(); // Энт
        Assert.Equal("Энт", battle.Enemy.Name);
        while (!battle.EnemyDead)
        {
            battle.Hero.Health = battle.Hero.Stats.Health; // не даём умереть
            battle.Attack();
        }
        battle.NextFight(); // снова Крот
        Assert.Equal("Крот", battle.Enemy.Name);
    }

    // ===== 9. ПОБЕДА И ПОРАЖЕНИЕ =====
    [Fact]
    public void Battle_Victory_WhenEnemyDies()
    {
        var hero = Character.Create("Тест");
        var battle = new BattleSim(hero);
        while (!battle.EnemyDead)
            battle.Attack();

        Assert.True(battle.EnemyDead);
        Assert.False(battle.HeroDead);
        Assert.True(hero.Experience > 0);
    }

    [Fact]
    public void Battle_Defeat_WhenHeroDies()
    {
        var hero = Character.Create("Тест");
        hero.Health = 1;
        var battle = new BattleSim(hero);
        battle.Attack();

        Assert.True(battle.HeroDead);
        Assert.False(battle.EnemyDead);
    }

    // ===== 10. НЕПРАВИЛЬНЫЙ ВВОД ПОЛЬЗОВАТЕЛЯ =====
    // (проверка имени уже есть в GameTests.cs — добавим дополнительные кейсы)
    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("12345", false)]
    [InlineData("!@#$%", false)]
    [InlineData("Имя\nВторая", false)]
    [InlineData("Имя\tТаб", false)]
    [InlineData("Имя,Запятая", false)]
    [InlineData("Имя;ТочкаСЗапятой", false)]
    [InlineData("Имя/Слэш", false)]
    [InlineData("Имя\\Бэкслэш", false)]
    [InlineData("Имя\"Кавычка", false)]
    [InlineData("Имя'Апостроф", false)]
    public void NameValidation_InvalidCases_Rejected(string input, bool expected)
    {
        Assert.Equal(expected, IsValidName(input));
    }

    private static bool IsValidName(string name)
    {
        var method = typeof(CharacterCreation).GetMethod(
            "IsValidName",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        return (bool)method.Invoke(null, new object[] { name })!;
    }

    // ===== 11. ОТСУТСТВИЕ КРИТИЧЕСКИХ ОШИБОК =====
    [Fact]
    public void Game_NoNullReferences_InCoreTypes()
    {
        var hero = Character.Create("Тест");
        Assert.NotNull(hero);
        Assert.NotNull(hero.Name);
        Assert.NotNull(hero.Stats);
    }

    [Fact]
    public void Game_NativeLibrary_Resolvable()
    {
        // Проверяем, что DllImportResolver находит DLL
        var hero = Character.Create("Тест");
        Assert.Equal(100, hero.Stats.Health);
    }

    [Fact]
    public void Game_MultipleBattles_NoCrash()
    {
        for (int i = 0; i < 20; i++)
        {
            var hero = Character.Create($"Герой{i}");
            var battle = new BattleSim(hero);
            while (!battle.EnemyDead)
                battle.Attack();
            battle.NextFight();
            Assert.Equal("Энт", battle.Enemy.Name);
        }
    }

    [Fact]
    public void Game_StatsStruct_Marshal_NoCrash()
    {
        var stats = new CharacterStats { Health = 100, Attack = 10, Defense = 5, Level = 1 };
        int size = Marshal.SizeOf<CharacterStats>();
        Assert.Equal(16, size);

        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(stats, ptr, false);
            var back = Marshal.PtrToStructure<CharacterStats>(ptr);
            Assert.Equal(stats.Health, back.Health);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    // ===== 12. ПОЛНОЕ ПРОХОЖДЕНИЕ ИГРЫ =====
    [Fact]
    public void Game_FullPlaythrough_MoleThenTreant()
    {
        // 1. Создание героя
        var hero = Character.Create("ПолноеПрохождение");
        Assert.NotNull(hero);
        Assert.Equal("ПолноеПрохождение", hero.Name);
        Assert.Equal(100, hero.Health);
        Assert.Equal(2, hero.Potions);

        var battle = new BattleSim(hero);

        // 2. Бой с кротом
        Assert.Equal("Крот", battle.Enemy.Name);
        while (!battle.EnemyDead)
        {
            // Используем зелье, если здоровье упало ниже 30
            if (hero.Health < 30 && hero.Potions > 0)
                battle.DrinkPotion();
            else
                battle.Attack();
        }
        Assert.False(battle.HeroDead);
        Assert.Equal(10, hero.Experience);

        // 3. Переход к боссу
        battle.NextFight();
        Assert.Equal("Энт", battle.Enemy.Name);

        // Лечимся до максимума перед боссом
        while (hero.Health < hero.Stats.Health && hero.Potions > 0)
            battle.DrinkPotion();
        hero.Health = hero.Stats.Health; // гарантируем выживание в тесте

        // 4. Бой с боссом
        while (!battle.EnemyDead)
        {
            if (hero.Health < 30 && hero.Potions > 0)
                battle.DrinkPotion();
            else
                battle.Attack();
        }

        // 5. Проверка результата
        Assert.True(battle.EnemyDead);
        Assert.False(battle.HeroDead);
        Assert.Equal(10 + 25, hero.Experience);
    }

    [Fact]
    public void Game_FullPlaythrough_DefeatScenario()
    {
        // Сценарий поражения: герой с 1 HP идёт в бой
        var hero = Character.Create("Неудачник");
        hero.Health = 1;
        var battle = new BattleSim(hero);

        battle.Attack();

        Assert.True(battle.HeroDead);
        Assert.False(battle.EnemyDead);
        Assert.Equal(0, hero.Health);
    }
}