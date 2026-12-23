using Godot;

public partial class CharacterCreation : Control
{
    [Signal]
    public delegate void NameConfirmedEventHandler(string heroName);

    public void Begin()
    {
        var input = GetNode<LineEdit>("HeroName");
        input.Clear();
        GetNode<Label>("Warning").Hide();
        input.GrabFocus();
    }

    private void OnNameSubmitted(string name)
    {
        CreateHero();
    }

    private void OnNameChanged(string name)
    {
        GetNode<Label>("Warning").Hide();
    }

    private void CreateHero()
    {
        var input = GetNode<LineEdit>("HeroName");
        string name = input.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("Введи имя героя");
            input.GrabFocus();
            return;
        }
        if (!IsValidName(name))
        {
            ShowError("Добавь буквы и убери спецсимволы");
            input.GrabFocus();
            return;
        }

        EmitSignal(SignalName.NameConfirmed, name);
    }

    private static bool IsValidName(string name)
    {
        bool hasLetter = false;
        foreach (char symbol in name)
        {
            if (char.IsLetter(symbol))
                hasLetter = true;
            else if (!char.IsDigit(symbol) && symbol != ' ' && symbol != '-' && symbol != '_')
                return false;
        }
        return hasLetter;
    }

    public void ShowError(string message)
    {
        var warning = GetNode<Label>("Warning");
        warning.Text = message;
        warning.Show();
    }
}
