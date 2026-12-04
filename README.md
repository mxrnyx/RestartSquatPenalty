# Restart Squat Penalty

A PC mod for Beat Saber 1.40.8. Restarting a song while notes remain starts the next attempt paused. Continue stays blocked until you complete the squat penalty.

## Features

- Configure the squat step from 1 to 20 in the mod settings (default: 2). The first penalized restart requires the selected number; each later restart adds that amount. For example, a step of 3 gives penalties of 3, 6, 9, and so on.
- No new penalty is assigned after the final note.
- A persistent total counter resets every 10 hours.
- The movable counter window appears in the Solo menu. Its position is saved between game sessions.
- Squat detection uses a downward VR head-camera movement of about 35 cm. If head tracking is unavailable, the song stays paused until tracking returns.

## Project layout

```text
src/
├── Core/                 # Saved settings and run counters
│   ├── PluginConfig.cs
│   └── RunState.cs
├── Gameplay/             # Restart penalty and squat detection
│   └── RestartPenaltyController.cs
├── UI/
│   ├── FloatingCounter/  # Movable Solo counter window
│   ├── Views/            # BSML layouts
│   ├── CounterPanel.cs
│   └── SettingsTab.cs
└── Plugin.cs             # BSIPA entry point and patches
```

## Build

Requires .NET SDK 8+, Beat Saber 1.40.8, BSIPA, BS_Utils, SiraUtil, and Beat Saber Markup Language (BSML). The build uses managed DLLs from the installed game and mods; those third-party files are not included.

```powershell
.\build.ps1 -BeatSaberDir "C:\path\to\Beat Saber"
```

To also copy the DLL into the selected game's `Plugins` folder, add `-Install` (close the game first).

## Install

Copy `RestartSquatPenalty.dll` into the game's `Plugins` folder. BSIPA, BS_Utils, SiraUtil, and BSML are required.

## License

MIT. See [LICENSE](LICENSE).

## Автор

Mornyx

---

# Restart Squat Penalty (Русский)

Мод для Beat Saber 1.40.8. Если нажать рестарт, пока в карте ещё остались ноты, следующая попытка начнётся на паузе. Продолжение разблокируется после выполнения штрафа приседаниями.

## Возможности

- В настройках мода можно задать шаг наказания от 1 до 20 приседаний (по умолчанию — 2). Первый рестарт требует выбранное число, каждый следующий добавляет такое же количество. Например: шаг 3 — это 3, 6, 9 приседаний.
- После последней ноты новый штраф не назначается.
- Общий счётчик приседаний обнуляется каждые 10 часов.
- Перемещаемая табличка счётчика отображается в меню Solo; её положение сохраняется между запусками игры.
- Приседание определяется по опусканию VR-камеры примерно на 35 см. Если трекинг головы временно недоступен, игра остаётся на паузе до его восстановления.

## Структура проекта

```text
src/
├── Core/                 # Сохранённые настройки и счётчики
│   ├── PluginConfig.cs
│   └── RunState.cs
├── Gameplay/             # Штраф за рестарт и распознавание приседаний
│   └── RestartPenaltyController.cs
├── UI/
│   ├── FloatingCounter/  # Перемещаемая табличка в Solo
│   ├── Views/            # Разметка BSML
│   ├── CounterPanel.cs
│   └── SettingsTab.cs
└── Plugin.cs             # Точка входа BSIPA и патчи
```

## Сборка

Нужны .NET SDK 8+, Beat Saber 1.40.8, BSIPA, BS_Utils, SiraUtil и Beat Saber Markup Language (BSML). Сборка ссылается на DLL из установленной игры и модов; сторонние файлы в репозиторий не включены.

```powershell
.\build.ps1 -BeatSaberDir "C:\путь\к\Beat Saber"
```

Чтобы также скопировать DLL в папку `Plugins` выбранной игры, добавьте `-Install` (игра должна быть закрыта).

## Установка

Скопируйте `RestartSquatPenalty.dll` в папку `Plugins` игры. Требуются BSIPA, BS_Utils, SiraUtil и BSML.

## Лицензия

MIT. См. [LICENSE](LICENSE).

## Author

Mornyx
