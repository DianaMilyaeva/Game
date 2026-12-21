using Godot;
using System.Collections.Generic;

public partial class GameSettings : Control
{
    private const string FilePath = "user://settings.cfg";
    private readonly ConfigFile config = new();
    private readonly List<Vector2I> sizes = new();
    private int savedVolume;
    private int selected;
    private int initialIndex;

    // Последний вариант в списке — весь экран в разрешении монитора.
    private bool Fullscreen => selected == sizes.Count - 1;

    public override void _Ready()
    {
        config.Load(FilePath);
        savedVolume = Mathf.Clamp(config.GetValue("audio", "volume", 35).AsInt32(), 0, 100);
        PreviewVolume(savedVolume);

        if (DisplayServer.GetName() == "headless") return;
        var window = GetWindow();
        var size = config.GetValue("video", "size", window.Size).AsVector2I();
        bool fullscreen = config.GetValue("video", "fullscreen", false).AsBool();
        FillSizes(size, fullscreen);
        SetWindowSize();
    }

    private void PreviewVolume(double percent)
    {
        GetNode<Label>("Fields/Percent").Text = $"{percent:0} %";
        AudioServer.SetBusMute(0, percent == 0);
        AudioServer.SetBusVolumeLinear(0, (float)percent / 100);
    }

    public void BeginEdit()
    {
        var window = GetWindow();
        FillSizes(window.Size, window.Mode == Window.ModeEnum.Fullscreen, currentWindow: true);
        initialIndex = selected;
        SelectSize(selected);

        var volume = GetNode<HSlider>("Fields/Volume");
        volume.Value = savedVolume;
        volume.GrabFocus();
    }

    private void FillSizes(Vector2I current, bool fullscreen, bool currentWindow = false)
    {
        int screen = GetWindow().CurrentScreen;
        var desktop = DisplayServer.ScreenGetUsableRect(screen);
        // Оставляем место для рамки окна и заголовка.
        var limit = desktop.Size - new Vector2I(24, 56);
        sizes.Clear();
        foreach (int width in new[] { 960, 1280, 1536, 1600, 1920, 2560, 3200 })
        {
            var size = new Vector2I(width, width * 9 / 16);
            if (size.X <= limit.X && size.Y <= limit.Y)
                sizes.Add(size);
        }

        // У окна, растянутого мышью, может быть нестандартный размер.
        bool fits = current.X >= 640 && current.Y >= 360 && current.X <= limit.X && current.Y <= limit.Y;
        if (!fullscreen && !sizes.Contains(current) && (fits || currentWindow))
            sizes.Add(current);

        selected = sizes.IndexOf(current);
        if (selected < 0)
            selected = Mathf.Max(0, sizes.IndexOf(new Vector2I(1280, 720)));

        sizes.Add(DisplayServer.ScreenGetSize(screen));
        if (fullscreen) selected = sizes.Count - 1;
    }

    private void PreviousSize()
    {
        SelectSize(selected == 0 ? sizes.Count - 1 : selected - 1);
    }

    private void NextSize()
    {
        SelectSize(selected == sizes.Count - 1 ? 0 : selected + 1);
    }

    private void SelectSize(int index)
    {
        selected = index;
        var size = sizes[selected];
        GetNode<Label>("Fields/Resolution").Text = $"{size.X} × {size.Y}";
        GetNode<Label>("Fields/Mode").Text = Fullscreen ? "Во весь экран" : "Окно";
    }

    private void SetWindowSize()
    {
        var window = GetWindow();
        if (Fullscreen)
        {
            window.Mode = Window.ModeEnum.Fullscreen;
            return;
        }

        var size = sizes[selected];
        if (window.Mode == Window.ModeEnum.Windowed && window.Size == size) return;
        var desktop = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        window.Mode = Window.ModeEnum.Windowed;
        window.Size = size;
        window.Position = desktop.Position + (desktop.Size - size) / 2;
    }

    public void Apply()
    {
        savedVolume = (int)GetNode<HSlider>("Fields/Volume").Value;
        if (selected != initialIndex)
            SetWindowSize();

        config.SetValue("audio", "volume", savedVolume);
        config.SetValue("video", "size", sizes[selected]);
        config.SetValue("video", "fullscreen", Fullscreen);
        if (config.Save(FilePath) != Error.Ok)
            GD.PushWarning("Не удалось сохранить настройки игры.");
    }

    public void Cancel() => PreviewVolume(savedVolume);
}
