using Godot;
using System;

public partial class Grove : Control
{
    private VBoxContainer menu = null!;
    private CharacterCreation creation = null!;
    private CharacterCard card = null!;
    private Battle battle = null!;
    private GameSettings settings = null!;
    private Character? hero;

    public override void _Ready()
    {
        menu = GetNode<VBoxContainer>("Menu/MainMenu");
        creation = GetNode<CharacterCreation>("Menu/Creation");
        card = GetNode<CharacterCard>("Menu/Card");
        battle = GetNode<Battle>("Menu/Battle");
        settings = GetNode<GameSettings>("Menu/Settings");

        menu.GetNode<Button>("Create").Pressed += OpenCreation;
        menu.GetNode<Button>("Fight").Pressed += OpenBattle;
        menu.GetNode<Button>("View").Pressed += OpenCard;
        menu.GetNode<Button>("Options").Pressed += OpenSettings;
        menu.GetNode<Button>("Exit").Pressed += QuitGame;

        creation.GetNode<Button>("Actions/Back").Pressed += OpenMenu;
        card.GetNode<Button>("Back").Pressed += OpenMenu;
        card.GetNode<Button>("Fight").Pressed += OpenBattle;
        battle.GetNode<Button>("Back").Pressed += OpenMenu;
        battle.GetNode<Button>("Restart").Pressed += OpenCreation;
        settings.GetNode<Button>("Apply").Pressed += ApplySettings;
        settings.GetNode<Button>("Cancel").Pressed += GoBack;

        OpenMenu();
        if (DisplayServer.GetName() != "headless")
            GetNode<AudioStreamPlayer>("Music").Play();
    }

    private void ShowScreen(Control screen, string title)
    {
        menu.Visible = screen == menu;
        creation.Visible = screen == creation;
        card.Visible = screen == card;
        battle.Visible = screen == battle;
        GetNode<Sprite2D>("Scenery/Hero").Visible = screen != battle;
        GetNode<Polygon2D>("Scenery/Shadow").Visible = screen != battle;
        settings.Visible = screen == settings;
        GetWindow().Title = title;
    }

    private void OpenMenu()
    {
        ShowScreen(menu, "Игра");
        var fight = menu.GetNode<Button>("Fight");
        var create = menu.GetNode<Button>("Create");
        fight.Visible = hero != null && hero.CanFight;
        create.ThemeTypeVariation = fight.Visible ? "Button" : "PrimaryButton";
        menu.GetNode<Button>("View").Visible = hero != null;
        menu.ThemeTypeVariation = hero == null ? "StartMenu" : "CompactMenu";
        if (fight.Visible) fight.GrabFocus();
        else create.GrabFocus();
    }

    private void OpenCreation()
    {
        ShowScreen(creation, "Создание героя");
        creation.Begin();
    }

    private void OnNameConfirmed(string name)
    {
        try
        {
            hero = Character.Create(name);
        }
        catch (Exception error) when (error is DllNotFoundException or BadImageFormatException
                                     or EntryPointNotFoundException or InvalidOperationException)
        {
            creation.ShowError("Не удалось загрузить CharacterCore.dll");
            GD.PushError(error.Message);
            return;
        }

        battle.Start(hero);
        OpenCard();
    }

    private void OpenCard()
    {
        if (hero == null) return;
        ShowScreen(card, "Мой персонаж");
        card.Display(hero);
        card.GetNode<Button>(hero.CanFight ? "Fight" : "Back").GrabFocus();
    }

    private void OpenBattle()
    {
        if (hero == null || !hero.CanFight) return;
        ShowScreen(battle, "Сражение");
        battle.Resume();
    }

    private void OpenSettings()
    {
        ShowScreen(settings, "Настройки");
        settings.BeginEdit();
    }

    private void ApplySettings()
    {
        settings.Apply();
        OpenMenu();
    }

    private void GoBack()
    {
        if (settings.Visible) settings.Cancel();
        OpenMenu();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel") && !menu.Visible)
            GoBack();
    }

    private void QuitGame()
    {
        GetTree().Quit();
    }
}
