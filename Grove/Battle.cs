using Godot;
using System;

public partial class Battle : Control
{
    private record Monster(string Name, int Health, int Attack, int Defense, int Experience, string Sprite);

    private readonly Monster mole = new("Крот", 32, 11, 2, 10, "Field/Mole");
    private readonly Monster treant = new("Энт", 48, 18, 4, 25, "Field/Treant");
    private readonly Monster boss = new("Древний энт", 54, 19, 4, 65, "Field/Elder");
    private Character hero = null!;
    private Monster enemy = null!;
    private int enemyHealth;
    private const int PotionHealth = 40;

    internal void Start(Character character)
    {
        hero = character;
        GetNode<Label>("HeroName").Text = hero.Name;
        BeginFight(mole);
    }

    internal void Resume()
    {
        if (!hero.CanFight) return;
        if (enemyHealth == 0) NextFight();
        else GetNode<Button>("Attack").GrabFocus();
    }

    private void NextFight()
    {
        if (!hero.CanFight || enemyHealth > 0) return;
        if (enemy == mole)
            BeginFight(treant);
        else if (enemy == treant)
            BeginFight(boss);
        GetNode<Button>("Attack").GrabFocus();
    }

    private void BeginFight(Monster monster)
    {
        enemy = monster;
        enemyHealth = enemy.Health;
        GetNode<Label>("EnemyName").Text = enemy.Name;
        GetNode<Label>("Title").Text = enemy == boss ? "Финал" : "Сражение";
        if (enemy == boss)
        {
            hero.Health = hero.Stats.Health;
            hero.Potions++;
            Refresh("Здоровье восстановлено\nПолучено зелье");
        }
        else
            Refresh($"Твой ход\nЗелье лечит до {PotionHealth} ед. здоровья");
    }

    private void Attack()
    {
        if (!hero.CanFight || enemyHealth == 0) return;

        int damage = Character.CalculateDamage(hero.Stats.Attack, enemy.Defense);
        var player = GetNode<Sprite2D>("Field/Hero");
        CreateTween().TweenProperty(player, "offset:x", 0f, 0.18).From(9f);
        enemyHealth = Math.Max(0, enemyHealth - damage);
        if (enemyHealth == 0)
        {
            hero.Experience += enemy.Experience;
            if (enemy == boss)
            {
                hero.HasWon = true;
                Finish("Победа!", "Древний энт повержен");
                return;
            }
            GetNode<Button>("Next").Text = enemy == treant ? "К финальному боссу" : "Следующий бой";
            Refresh($"Победа! Получено опыта +{enemy.Experience}\nВсего опыта {hero.Experience}");
            GetNode<Button>("Next").GrabFocus();
            return;
        }
        CounterAttack($"Твой удар −{damage}");
    }

    private void DrinkPotion()
    {
        if (!hero.CanFight || enemyHealth == 0 || hero.Potions == 0) return;
        int heal = Math.Min(PotionHealth, hero.Stats.Health - hero.Health);
        if (heal == 0) return;

        hero.Potions--;
        hero.Health += heal;
        CounterAttack($"Зелье +{heal}");
        if (hero.Health > 0) GetNode<Button>("Attack").GrabFocus();
    }

    private void CounterAttack(string action)
    {
        int damage = Character.CalculateDamage(enemy.Attack, hero.Stats.Defense);
        var sprite = GetNode<Sprite2D>(enemy.Sprite);
        CreateTween().TweenProperty(sprite, "offset:x", 0f, 0.18).From(-9f).SetDelay(0.18);
        hero.Health = Math.Max(0, hero.Health - damage);
        if (hero.Health == 0)
        {
            Finish("Поражение", "Герой пал в бою");
            return;
        }
        Refresh($"{action}\n{enemy.Name} наносит {damage} ед. урона");
    }

    private void Finish(string title, string message)
    {
        GetNode<Label>("Title").Text = title;
        Refresh($"{message}\nВсего опыта {hero.Experience}");
        GetNode<Button>("Restart").GrabFocus();
    }

    private void Refresh(string message)
    {
        GetNode<Label>("Message").Text = message;
        GetNode<Label>("EnemyHealth").Text = $"{enemyHealth} / {enemy.Health}";
        GetNode<Label>("HeroHealth").Text = $"{hero.Health} / {hero.Stats.Health}";
        GetNode<ProgressBar>("EnemyBar").Value = 100.0 * enemyHealth / enemy.Health;
        GetNode<ProgressBar>("HeroBar").Value = 100.0 * hero.Health / hero.Stats.Health;
        GetNode<Sprite2D>("Field/Hero").Visible = hero.Health > 0;
        GetNode<Polygon2D>("Field/HeroShadow").Visible = hero.Health > 0;
        GetNode<Sprite2D>("Field/Mole").Visible = enemy == mole && enemyHealth > 0;
        GetNode<Sprite2D>("Field/Treant").Visible = enemy == treant && enemyHealth > 0;
        GetNode<Sprite2D>("Field/Elder").Visible = enemy == boss && enemyHealth > 0;
        GetNode<Polygon2D>("Field/EnemyShadow").Visible = enemyHealth > 0;
        GetNode<Polygon2D>("Field/EnemyShadow").Scale = enemy == boss ? new Vector2(2, 2) : Vector2.One;

        bool fighting = hero.CanFight && enemyHealth > 0;
        var potion = GetNode<Button>("Potion");
        potion.Text = $"Зелье ({hero.Potions})";
        potion.Visible = fighting;
        potion.Disabled = hero.Potions == 0 || hero.Health == hero.Stats.Health;
        GetNode<Button>("Attack").Visible = fighting;
        GetNode<Button>("Next").Visible = hero.CanFight && enemyHealth == 0;
        GetNode<Button>("Restart").Visible = !hero.CanFight;
    }
}
