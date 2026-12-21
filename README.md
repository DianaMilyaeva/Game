# Создание персонажа

[Задача № 1 «Начало начал»](https://github.com/DianaMilyaeva/Game/issues/1). Графическая версия на Godot .NET для Windows x64. Интерфейс написан на C#, начальные характеристики персонажа задаёт библиотека C++.

## Запуск

Скачайте проект целиком. Если это ZIP-архив, распакуйте его и запустите [Build/Grove.exe](Build/Grove.exe). Файл `Grove.pck` и папка `data_Grove_windows_x86_64` должны оставаться рядом с ним.

1. Нажмите «Создать персонажа», введите имя и нажмите Enter.
2. Проверьте карточку героя. В начале у него 100 единиц здоровья, атака 10, защита 5 и уровень 1.
3. Нажмите «К меню» и выберите «Мой персонаж», чтобы снова открыть карточку.

Персонаж доступен до закрытия игры. В настройках можно изменить громкость, выбрать размер окна или перейти в полноэкранный режим. Кнопка «Применить» сохраняет настройки между запусками. Клавиша Esc отменяет изменения.

## Как устроен проект

В [Grove.tscn](Grove/Grove.tscn) есть фон, музыка и четыре экрана. Их можно открыть в Godot по отдельности. Общие цвета, шрифты и стили кнопок заданы в [MenuTheme.tres](Grove/MenuTheme.tres).

| Экран | Что в нём происходит |
| --- | --- |
| [Основное меню](Grove/MainMenu.tscn) | `VBoxContainer` размещает кнопки по вертикали. После создания героя появляется «Мой персонаж». |
| [Создание героя](Grove/CharacterCreation.tscn) | [CharacterCreation.cs](Grove/CharacterCreation.cs) проверяет имя и передаёт его сигналом `NameConfirmed`. |
| [Карточка](Grove/CharacterCard.tscn) | [CharacterCard.cs](Grove/CharacterCard.cs) выводит имя и четыре характеристики в узлах `Label`. |
| [Настройки](Grove/Settings.tscn) | [GameSettings.cs](Grove/GameSettings.cs) управляет громкостью и разрешением окна. |

## Как создаётся персонаж

Метод `OnNameConfirmed` получает имя из формы и вызывает `Character.Create`. C++ записывает начальные характеристики в структуру `CharacterStats`. C# объединяет характеристики с именем и открывает карточку.

| Файл | Назначение |
| --- | --- |
| [CharacterCore/Character.cpp](CharacterCore/Character.cpp) | Структура характеристик и функция `CreateCharacter` |
| [Grove/Character.cs](Grove/Character.cs) | Загрузка `CharacterCore.dll` и вызов C++ из C# |
| [Grove/Grove.cs](Grove/Grove.cs) | Переходы между экранами и хранение текущего героя |

## Сборка из исходников

Для разработки нужны Godot 4.8 .NET, .NET SDK 10 и Visual Studio или Build Tools с компонентами C++ для x64 и Windows SDK.

1. Откройте PowerShell в корне проекта и выполните `.\Grove\Build.ps1`. Скрипт соберёт библиотеку C++ и проект C#.
2. Импортируйте [Grove/project.godot](Grove/project.godot) в Godot .NET и запустите сцену клавишей F5.
3. Для обновления готовой сборки установите шаблоны экспорта соответствующей версии Godot .NET и выберите профиль `Windows Desktop`. Экспорт настроен на `Build/Grove.exe`.

[Авторы графики, шрифтов и музыки](Grove/Art/CREDITS.txt) · [Лицензии сборки](Build/Licenses)
