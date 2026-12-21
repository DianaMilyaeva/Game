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
    // В редакторе Godot загружает сборку из памяти, поэтому указываем каталог DLL явно.
    static Character()
    {
        string folder = Godot.OS.HasFeature("editor")
            ? Godot.ProjectSettings.GlobalizePath("res://.native")
            : AppContext.BaseDirectory;
        NativeLibrary.SetDllImportResolver(typeof(Character).Assembly, (name, _, _) =>
            name == "CharacterCore.dll" ? NativeLibrary.Load(Path.Combine(folder, name)) : IntPtr.Zero);
    }

    [DllImport("CharacterCore.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int CreateCharacter(out CharacterStats stats);

    internal static Character Create(string name)
    {
        if (CreateCharacter(out var stats) != 1)
            throw new InvalidOperationException("Ошибка создания персонажа.");
        return new Character(name, stats);
    }
}
