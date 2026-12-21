using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Godot;
using Xunit;

namespace Game.Tests;
public class GameTests
{
    // 1. ЗАПУСК ИГРЫ
    [Fact]
    public void Game_Assembly_Loads_WithoutErrors()
    {
        var assembly = typeof(Character).Assembly;
        Assert.NotNull(assembly);
        Assert.False(string.IsNullOrEmpty(assembly.FullName));
    }
    [Fact]
    public void Game_RequiredTypes_Exist()
    {
        var assembly = typeof(Character).Assembly;
        Assert.NotNull(assembly.GetType("Grove"));
        Assert.NotNull(assembly.GetType("GameSettings"));
        Assert.NotNull(assembly.GetType("CharacterCreation"));
        Assert.NotNull(assembly.GetType("CharacterCard"));
        Assert.NotNull(assembly.GetType("Character"));
    }
    [Fact]
    public void Game_GodotAssembly_IsReferenceable()
    {
        // Проверяем, что сборка Godot доступна (иначе игра не запустится)
        var godotType = Type.GetType("Godot.Node, GodotSharp");
        Assert.NotNull(godotType);
    }
    // 2. ГЛАВНОЕ МЕНЮ (логика переходов)
    private enum Screen { Menu, Creation, Card, Settings }
    private sealed class MenuFlow
    {
        public Screen Current { get; private set; } = Screen.Menu;
        public Character? Hero { get; private set; }
        public bool CanViewCard => Hero != null;
        public void OpenMenu() => Current = Screen.Menu;
        public void OpenCreation() => Current = Screen.Creation;
        public void OpenSettings() => Current = Screen.Settings;
        public void OpenCard()
        {
            if (Hero == null) return;
            Current = Screen.Card;
        }
        public void SetHero(Character hero) => Hero = hero;
    }
    [Fact]
    public void Menu_InitialState_IsMenu()
    {
        var flow = new MenuFlow();
        Assert.Equal(Screen.Menu, flow.Current);
        Assert.False(flow.CanViewCard);
    }
    [Fact]
    public void Menu_OpenCreation_ShowsCreation()
    {
        var flow = new MenuFlow();
        flow.OpenCreation();
        Assert.Equal(Screen.Creation, flow.Current);
    }
    [Fact]
    public void Menu_OpenSettings_ShowsSettings()
    {
        var flow = new MenuFlow();
        flow.OpenSettings();
        Assert.Equal(Screen.Settings, flow.Current);
    }
    [Fact]
    public void Menu_OpenCard_WithoutHero_DoesNothing()
    {
        var flow = new MenuFlow();
        flow.OpenCard();
        Assert.Equal(Screen.Menu, flow.Current);
    }
    [Fact]
    public void Menu_OpenCard_WithHero_ShowsCard()
    {
        var flow = new MenuFlow();
        flow.SetHero(Character.Create("Тест"));
        flow.OpenCard();
        Assert.Equal(Screen.Card, flow.Current);
        Assert.True(flow.CanViewCard);
    }
    [Fact]
    public void Menu_GoBack_ReturnsToMenu()
    {
        var flow = new MenuFlow();
        flow.OpenSettings();
        flow.OpenMenu();
        Assert.Equal(Screen.Menu, flow.Current);
    }
    // 3. СОЗДАНИЕ ПЕРСОНАЖА
    [Fact]
    public void Character_Create_WithValidName_ReturnsHero()
    {
        var hero = Character.Create("Александр");
        Assert.NotNull(hero);
        Assert.Equal("Александр", hero.Name);
    }
    [Fact]
    public void Character_Create_RepeatedCalls_Work()
    {
        for (int i = 0; i < 50; i++)
        {
            var hero = Character.Create($"Герой{i}");
            Assert.NotNull(hero);
        }
    }
    // 4. ВВОД ИМЕНИ
    private static bool IsValidName(string name)
    {
        var method = typeof(CharacterCreation).GetMethod(
            "IsValidName",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        return (bool)method.Invoke(null, new object[] { name })!;
    }
    [Theory]
    [InlineData("Александр", true)]
    [InlineData("Мария123", true)]
    [InlineData("Иван Петров", true)]
    [InlineData("Герой-Мастер", true)]
    [InlineData("user_name", true)]
    [InlineData("A", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("123", false)]
    [InlineData("!!!", false)]
    [InlineData("Имя@#$", false)]
    [InlineData("Имя\nНовое", false)]
    [InlineData("Имя.", false)]
    public void NameValidation_Cases(string input, bool expected)
    {
        Assert.Equal(expected, IsValidName(input));
    }
    [Fact]
    public void NameValidation_TrimsWhitespace()
    {
        string name = "  Александр  ".Trim();
        Assert.True(IsValidName(name));
    }
    // 5. ХАРАКТЕРИСТИКИ ПЕРСОНАЖА
    [Fact]
    public void Character_Stats_ArePositive()
    {
        var hero = Character.Create("Тест");
        Assert.True(hero.Stats.Health > 0, "Health должен быть > 0");
        Assert.True(hero.Stats.Attack > 0, "Attack должен быть > 0");
        Assert.True(hero.Stats.Defense >= 0, "Defense должен быть >= 0");
        Assert.True(hero.Stats.Level >= 1, "Level должен быть >= 1");
    }
    [Fact]
    public void Character_Stats_StructLayout_Is16Bytes()
    {
        // 4 int * 4 байта = 16 байт, LayoutKind.Sequential
        Assert.Equal(16, Marshal.SizeOf<CharacterStats>());
    }
    [Fact]
    public void Character_Stats_AllFieldsAccessible()
    {
        var hero = Character.Create("Тест");
        Assert.NotEqual(0, hero.Stats.Health + hero.Stats.Attack + hero.Stats.Defense + hero.Stats.Level);
    }
    // 6. ВЗАИМОДЕЙСТВИЕ C# ↔ C++ DLL
    [Fact]
    public void Native_Dll_Exists()
    {
        string folder = Godot.OS.HasFeature("editor") ? Godot.ProjectSettings.GlobalizePath("res://.native") : AppContext.BaseDirectory;
        string dllPath = Path.Combine(folder, "CharacterCore.dll");
        Assert.True(File.Exists(dllPath), $"CharacterCore.dll не найдена: {dllPath}");
    }
    [Fact]
    public void Native_Dll_Loads_WithoutErrors()
    {
        string folder = Godot.OS.HasFeature("editor") ? Godot.ProjectSettings.GlobalizePath("res://.native"): AppContext.BaseDirectory;
        string dllPath = Path.Combine(folder, "CharacterCore.dll");
        var handle = NativeLibrary.Load(dllPath);
        Assert.NotEqual(IntPtr.Zero, handle);
        NativeLibrary.Free(handle);
    }
    [Fact]
    public void Native_Dll_CreateCharacter_ReturnsSuccess()
    {
        // Полный вызов через C#-обёртку Character.Create
        // Если DLL не загрузится или символ не найдётся — тест упадёт
        var hero = Character.Create("Проверка");
        Assert.NotNull(hero);
        Assert.NotNull(hero.Stats);
    }
    [Fact]
    public void Native_Dll_StructMarshal_Matches()
    {
        // Проверяем, что маршаллинг структуры не ломает данные
        var stats = new CharacterStats { Health = 100, Attack = 20, Defense = 5, Level = 1 };
        IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<CharacterStats>());
        try
        {
            Marshal.StructureToPtr(stats, ptr, false);
            var back = Marshal.PtrToStructure<CharacterStats>(ptr);
            Assert.Equal(stats.Health, back.Health);
            Assert.Equal(stats.Attack, back.Attack);
            Assert.Equal(stats.Defense, back.Defense);
            Assert.Equal(stats.Level, back.Level);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }
    [Fact]
    public void Native_Dll_EntryPoint_IsCallable()
    {
        // Проверяем, что метод CreateCharacter доступен через P/Invoke
        var create = typeof(Character).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!;
        Assert.NotNull(create);
        var result = create.Invoke(null, new object[] { "PInvokeTest" });
        Assert.NotNull(result);
    }
}