using Godot;

public partial class CharacterCard : Control
{
    internal void Display(Character hero)
    {
        var name = GetNode<Label>("HeroName");
        name.Text = hero.Name;
        FitName(name);

        GetNode<Label>("Stats/HealthValue").Text = hero.Health.ToString();
        GetNode<Label>("Stats/AttackValue").Text = hero.Stats.Attack.ToString();
        GetNode<Label>("Stats/DefenseValue").Text = hero.Stats.Defense.ToString();
        GetNode<Label>("Stats/LevelValue").Text = hero.Stats.Level.ToString();
        GetNode<Label>("Resources").Text = $"Опыт {hero.Experience}       Зелья {hero.Potions}";
        GetNode<Button>("Fight").Visible = hero.Health > 0;
        GetNode<Button>("Back").OffsetLeft = hero.Health > 0 ? 332 : 76;
    }

    // Длинное имя должно поместиться в одну строку.
    private static void FitName(Label label)
    {
        label.RemoveThemeFontSizeOverride("font_size");
        int size = label.GetThemeFontSize("font_size");
        var font = label.GetThemeFont("font");
        while (size > 18 && font.GetStringSize(label.Text, fontSize: size).X > 525)
            size--;

        label.AddThemeFontSizeOverride("font_size", size);
    }
}
