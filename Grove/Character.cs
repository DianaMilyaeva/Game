using System;
using System.IO;
using System.Runtime.InteropServices;

// Четыре 32-битных числа в том же порядке, что и в C++.
[StructLayout(LayoutKind.Sequential)]
internal struct CharacterStats
{
    public int Health;
    public int Attack;
    public int Defense;
    public int Level;
}

internal sealed record Character(string Name, CharacterStats Stats)
{
    internal int Health { get; set; } = Stats.Health;
    internal int Experience { get; set; }
    internal int Potions { get; set; } = 2;
    internal bool HasWon { get; set; }
    internal bool CanFight => Health > 0 && !HasWon;

    // В редакторе Godot загружает сборку из памяти, поэтому указываем каталог DLL явно.
    static Character()
    {
        string folder = Godot.OS.HasFeature("editor")
            ? Path.Combine(Godot.ProjectSettings.GlobalizePath("res://"), "..", ".native")
            : AppContext.BaseDirectory;
        NativeLibrary.SetDllImportResolver(typeof(Character).Assembly, (name, _, _) =>
            name == "CharacterCore.dll" ? NativeLibrary.Load(Path.Combine(folder, name)) : IntPtr.Zero);
    }

    [DllImport("CharacterCore.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int CreateCharacter(out CharacterStats stats);

    [DllImport("CharacterCore.dll", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int CalculateDamage(int attack, int defense);

    internal static Character Create(string name)
    {
        if (CreateCharacter(out var stats) != 1)
            throw new InvalidOperationException("Ошибка создания персонажа.");
        return new Character(name, stats);
    }
}
