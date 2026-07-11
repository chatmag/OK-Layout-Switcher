# OK Layout Switcher 2.2

🇺🇦 [Українською](#-українською) · 🇬🇧 [English](#-english)

---

## 🇺🇦 Українською

Перемикання розкладки клавіатури **одиночним натисканням модифікатора** (тапнув правий Ctrl → російська, тапнув правий Shift → українська тощо).

Головна перевага: перемикання **реально спрацьовує всередині Electron/Chromium-застосунків** (Claude, Teams, VS Code), які ігнорують звичайний шлях Windows, **і коректно працює у віддалених сесіях** — VMware Horizon та RDP, не ламаючи Ctrl+C / Ctrl+V і не «підвішуючи» сесію.

### Який файл обрати

| Файл | Розмір | Коли брати |
|---|---|---|
| **`OK_LayoutSwitcher.exe`** | ~185 КБ | На машині **встановлено .NET 8 Desktop Runtime**. Легкий варіант. |
| **`OK_LayoutSwitcher (without dotnet).exe`** | ~68 МБ | **Нічого встановлювати не потрібно** — рантайм уже всередині (self-contained, один файл). Універсальний варіант для будь-якої машини. |

Обидва файли портативні: копіюєш будь-куди й запускаєш, інсталяція не потрібна.

> .NET 8 Desktop Runtime (для легкого варіанта): https://dotnet.microsoft.com/download/dotnet/8.0 → «Desktop Runtime», x64.

### Запуск і налаштування

1. Запусти exe — у системному треї з'явиться значок (EN / RU / UA).
2. Під час **першого запуску** відкриється вікно налаштувань. Признач мову на клавішу: натисни «задати» й **тапни потрібну клавішу-модифікатор**.
3. Розкладки за замовчуванням:
   - **EN** — лівий Ctrl
   - **RU** — правий Ctrl
   - **UA** — правий Shift
4. Галка **«Запускати під час старту Windows»** прописує автозапуск у реєстр поточного користувача.

Налаштування зберігаються у `%APPDATA%\LayoutSwitcher\settings.json`.

### Віддалені сесії (VMware Horizon / RDP)

Щоб мова **дзеркалилась** із локальної сесії у віддалену, а Ctrl+C/V працювали:

1. У клієнті Horizon увімкни **«Extend local IME to hosted application»** — через цю опцію мова транслюється в сесію.
2. У RDP-сесії переконайся, що **дозволено доступ до буфера обміну** (інакше Ctrl+C/V не переноситимуть дані між локаллю та віддаленою машиною — це налаштування RDP, а не програми).

Для таких клієнтів перемикач працює в «делікатному» режимі (надсилає лише штатний запит зміни мови, без прийомів, що спричиняють зависання). Список процесів-клієнтів задається у `settings.json`, поле **`RemoteAppProcesses`**. За замовчуванням увімкнено **три** клієнти — VMware Horizon, Windows Terminal і класичний RDP:

```json
"RemoteAppProcesses": ["vmware-view", "WindowsTerminal", "mstsc"]
```

Щоб додати ще якийсь клієнт (наприклад, `msrdc` — клієнт Azure Virtual Desktop) — допиши ім'я процесу без `.exe`, перезапуск програми підхопить зміни:

```json
"RemoteAppProcesses": ["vmware-view", "WindowsTerminal", "mstsc", "msrdc"]
```

### Історія версій

**2.2** (15.06.2026)
- Українська тепер перемикається на **встановлений варіант розкладки** (наприклад *Ukrainian Enhanced* — апостроф замість Ё), а не додає в систему другу «звичайну» українську. Реальні KLID читаються з реєстру; старий ідентифікатор у `settings.json` мігрує автоматично.

**2.1**
- Виправлено роботу у **VMware Horizon / RDP**: хук нічого не придушує й не інжектує — немає «залиплого» модифікатора, **Ctrl+C / Ctrl+V працюють**.
- Прибрано **зависання сесії** під час перемикання мови (делікатний режим для віддалених клієнтів).
- **Список віддалених клієнтів налаштовується** (`RemoteAppProcesses`); за замовчуванням три — VMware Horizon, Windows Terminal, класичний RDP.
- Фікс для Electron/Chromium (Claude, Teams, VS Code) збережено.

### ☕ Подякувати кавою :)

```
Support / Підтримка:  chatmag@gmail.com
Donat card:           4441114453661751
```

---

## 🇬🇧 English

Switches the keyboard layout with a **single tap of a modifier key** (tap Right Ctrl → Russian, tap Right Shift → Ukrainian, etc.).

The whole point: the switch **actually takes effect inside Electron/Chromium apps** (Claude, Teams, VS Code), which ignore the normal Windows path, **and works correctly in remote sessions** — VMware Horizon and RDP — without breaking Ctrl+C / Ctrl+V or freezing the session.

### Which file to choose

| File | Size | When to use |
|---|---|---|
| **`OK_LayoutSwitcher.exe`** | ~185 KB | The machine **has .NET 8 Desktop Runtime** installed. Lightweight build. |
| **`OK_LayoutSwitcher (without dotnet).exe`** | ~68 MB | **Nothing to install** — the runtime is bundled inside (self-contained, single file). Universal build for any machine. |

Both files are portable: copy them anywhere and run — no installation needed.

> .NET 8 Desktop Runtime (for the lightweight build): https://dotnet.microsoft.com/download/dotnet/8.0 → "Desktop Runtime", x64.

### Run & configure

1. Run the exe — a tray icon appears (EN / RU / UA).
2. On **first launch** the settings window opens. Assign a language to a key: click "capture" and **tap the desired modifier key**.
3. Default layouts:
   - **EN** — Left Ctrl
   - **RU** — Right Ctrl
   - **UA** — Right Shift
4. The **"Start with Windows"** checkbox writes an autostart entry to the current user's registry.

Settings are stored in `%APPDATA%\LayoutSwitcher\settings.json`.

### Remote sessions (VMware Horizon / RDP)

So that the language is **mirrored** from the local session into the remote one, and Ctrl+C/V keep working:

1. In the Horizon client, enable **"Extend local IME to hosted application"** — this option streams the language into the session.
2. In the RDP session, make sure **clipboard access is allowed** (otherwise Ctrl+C/V won't move data between local and remote — this is an RDP setting, not the app's).

For such clients the switcher runs in a "gentle" mode (it sends only the standard layout-change request, avoiding the tricks that cause freezing). The list of client processes is set in `settings.json`, field **`RemoteAppProcesses`**. **Three** clients are enabled by default — VMware Horizon, Windows Terminal and classic RDP:

```json
"RemoteAppProcesses": ["vmware-view", "WindowsTerminal", "mstsc"]
```

To add yet another client (e.g. `msrdc` — the Azure Virtual Desktop client), append the process name without `.exe`; a restart picks up the change:

```json
"RemoteAppProcesses": ["vmware-view", "WindowsTerminal", "mstsc", "msrdc"]
```

### Version history

**2.2** (2026-06-15)
- Ukrainian now switches to the **installed layout variant** (e.g. *Ukrainian Enhanced* — apostrophe instead of Ё) instead of adding a second "standard" Ukrainian to the system. Real KLIDs are read from the registry; the old id in `settings.json` migrates automatically.

**2.1**
- **Fixed VMware Horizon / RDP**: the hook no longer suppresses or injects watched keys — no "stuck" modifier, **Ctrl+C / Ctrl+V work**.
- Removed the **session freeze** on layout switch (gentle mode for remote clients).
- **Remote-client list is configurable** (`RemoteAppProcesses`); three enabled by default — VMware Horizon, Windows Terminal, classic RDP.
- The Electron/Chromium fix (Claude, Teams, VS Code) is kept unchanged.

### ☕ Buy me a coffee :)

```
Support / Підтримка:  chatmag@gmail.com
Donat card:           4441114453661751
```

---

© Yarovyi Serhii · chatmag@gmail.com
