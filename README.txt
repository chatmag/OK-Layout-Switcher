================================================================================
  OK Layout Switcher v2.0
  © Yarovyi Serhii  chatmag@gmail.com
================================================================================


════════════════════════════════════════════════════════════════════════════════
  УКРАЇНСЬКА
════════════════════════════════════════════════════════════════════════════════

ЩО ЦЕ ЗА ПРОГРАМА
───────────────────
OK Layout Switcher — системний трей-застосунок для Windows, який перемикає
розкладку клавіатури одним натисканням службової клавіші. Замість звичного
Alt+Shift достатньо просто натиснути та відпустити, наприклад, правий Ctrl —
і розкладка зміниться миттєво.

Програма замінює "Alt SwitchER" і вирішує головну його проблему: стандартне
перемикання не працює у застосунках на базі Electron / Chromium — Claude
Desktop, Microsoft Teams, VS Code, Slack та подібних. OK Layout Switcher
надсилає сигнал зміни розкладки безпосередньо у внутрішнє вікно Chromium,
тому перемикання спрацьовує скрізь.


ДВА ВАРІАНТИ ЗАПУСКУ
─────────────────────
У комплекті два виконувані файли:

1. LayoutSwitcher.exe (~65 МБ) — повністю автономний, не потребує .NET.
   Рекомендується для більшості користувачів. Просто завантажте й запустіть.

2. LayoutSwitcher.exe у папці publish-no-runtime\ (~170 КБ) — компактна
   версія для тих, у кого вже встановлено .NET 8 Desktop Runtime.
   Завантажте .NET 8 Runtime за посиланням: https://dotnet.microsoft.com/download/dotnet/8.0

Якщо Windows показує попередження безпеки під час запуску — натисніть правою
кнопкою миші на файл → "Властивості" → встановіть галочку "Розблокувати"
→ ОК. Або в PowerShell виконайте: Unblock-File "шлях\до\LayoutSwitcher.exe"


ЩО ВМІЄ ПРОГРАМА
──────────────────
• До 4 незалежних слотів розкладок, кожен налаштовується окремо.
• Для кожного слота:
    – вибір розкладки зі списку встановлених у Windows;
    – призначення будь-якої службової клавіші (Ctrl, Shift, Alt тощо);
    – вмикання / вимикання слота галочкою "Use".
• Перемикання — одинарне натискання службової клавіші без жодних інших.
  Комбінації (Ctrl+C, Ctrl+V, Alt+Tab тощо) працюють у звичайному режимі.
• Іконка у треї показує двобуквений код поточної розкладки (EN, RU, UA…),
  розмір і якість іконки автоматично адаптуються до DPI монітора.
• Автозавантаження з Windows — одна галочка в налаштуваннях.
• При першому запуску автоматично відкривається вікно налаштувань.
• Якщо в системі немає якоїсь із раніше збережених розкладок — відповідний
  слот вимикається автоматично, без помилок.
• Програма запускається в єдиному екземплярі (повторний запуск повідомляє
  про вже запущений процес).
• Не потребує прав адміністратора для роботи та перемикання розкладок.
  Права адміністратора потрібні лише для запису в реєстр автозавантаження —
  Windows сама запитає підтвердження, якщо вони знадобляться.


ПЕРЕВАГИ
─────────
✓ Працює в Electron / Chromium застосунках — там, де звичайне перемикання
  не спрацьовує (Claude Desktop, Teams, VS Code, Slack, Discord тощо).
✓ Одна клавіша замість комбінації — швидше й зручніше.
✓ До 4 мов одночасно, кожна на своїй клавіші.
✓ Нульовий вплив на комбінації клавіш — Ctrl+C, Ctrl+V, Alt+Tab та інші
  продовжують працювати без змін.
✓ Не потребує прав адміністратора для щоденного використання.
✓ Легка і не навантажує систему.


ЯК КОРИСТУВАТИСЯ
─────────────────
1. Запустіть LayoutSwitcher.exe. У системному треї з'явиться іконка з
   кодом поточної розкладки.

2. Налаштування: двічі клацніть іконку або правою кнопкою → "Settings…"

3. У вікні налаштувань:
   • Виберіть розкладку зі списку для кожного слота.
   • Натисніть кнопку з назвою клавіші — у діалозі, що відкриється,
     натисніть потрібну клавішу на клавіатурі, щоб призначити її.
   • Установіть галочку "Use" для кожного активного слота.
   • За потреби ввімкніть "Run at Windows startup".
   • Натисніть OK, щоб зберегти.

4. Для перемикання розкладки просто натисніть і відпустіть призначену
   клавішу (без жодних інших клавіш).

5. Щоб закрити програму: правою кнопкою по іконці в треї → "Exit".

Дефолтні призначення (перший запуск):
   Left Ctrl  → English (EN)
   Right Ctrl → Russian (RU)
   Right Shift → Ukrainian (UA)
   4-й слот   → порожній, вимкнений


════════════════════════════════════════════════════════════════════════════════
  ENGLISH
════════════════════════════════════════════════════════════════════════════════

WHAT IS THIS
─────────────
OK Layout Switcher is a Windows system-tray application that switches the
keyboard layout with a single key tap. Instead of pressing Alt+Shift, you
simply tap a modifier key on its own — for example, tap Right Ctrl — and the
layout switches instantly.

The app replaces "Alt SwitchER" and solves its core limitation: the standard
Windows layout-change signal is silently ignored by Electron / Chromium-based
apps — Claude Desktop, Microsoft Teams, VS Code, Slack, and similar. OK Layout
Switcher sends the layout-change event directly into the Chromium inner window,
so switching works everywhere.


TWO EXECUTABLE VARIANTS
────────────────────────
The package includes two executables:

1. LayoutSwitcher.exe (~65 MB) — fully self-contained, no .NET required.
   Recommended for most users. Just download and run.

2. LayoutSwitcher.exe in the publish-no-runtime\ folder (~170 KB) — a compact
   build for systems where .NET 8 Desktop Runtime is already installed.
   Download .NET 8 Runtime at: https://dotnet.microsoft.com/download/dotnet/8.0

If Windows shows a security warning on launch, right-click the file →
"Properties" → check "Unblock" → OK. Or run in PowerShell:
Unblock-File "path\to\LayoutSwitcher.exe"


FEATURES
─────────
• Up to 4 independent language slots, each configured separately.
• Per slot:
    – layout selected from a dropdown of all layouts installed in Windows;
    – any modifier key assigned (Ctrl, Shift, Alt, etc.);
    – enable / disable via the "Use" checkbox.
• Switching triggers on a solo key tap — press and release with no other key.
  Key combinations (Ctrl+C, Ctrl+V, Alt+Tab, etc.) work without interference.
• Tray icon shows the two-letter code of the current layout (EN, RU, UA…);
  icon size and quality auto-scale to the system DPI.
• Run at Windows startup — one checkbox in settings.
• Settings dialog opens automatically on first launch.
• If a previously saved layout is no longer installed in Windows, its slot is
  silently disabled on startup — no errors or dialogs.
• Single-instance enforcement: launching a second copy shows a notification.
• No administrator rights required for daily use and layout switching.
  Admin elevation is requested only when writing the startup registry entry,
  and only if Windows deems it necessary.


ADVANTAGES
───────────
✓ Works in Electron / Chromium apps where standard switching fails —
  Claude Desktop, Teams, VS Code, Slack, Discord, and others.
✓ One key tap instead of a key combo — faster and more ergonomic.
✓ Up to 4 languages simultaneously, each on its own key.
✓ Zero interference with shortcuts — Ctrl+C, Ctrl+V, Alt+Tab and all other
  combinations continue to work exactly as before.
✓ No administrator rights required for everyday use.
✓ Lightweight, minimal system footprint.


HOW TO USE
───────────
1. Run LayoutSwitcher.exe. A tray icon showing the current layout code
   appears in the system notification area.

2. Open settings: double-click the tray icon, or right-click → "Settings…"

3. In the settings window:
   • Choose a layout from the dropdown for each slot.
   • Click the key button — in the dialog that opens, press the key you want
     to assign; the dialog closes and the button updates.
   • Check "Use" for each active slot.
   • Optionally enable "Run at Windows startup".
   • Click OK to save.

4. To switch the layout, simply tap and release the assigned key
   (without pressing any other key at the same time).

5. To exit: right-click the tray icon → "Exit".

Default assignments (first launch):
   Left Ctrl   → English (EN)
   Right Ctrl  → Russian (RU)
   Right Shift → Ukrainian (UA)
   Slot 4      → empty, disabled


================================================================================
  Support / Підтримка:  chatmag@gmail.com
  Donat card:           4441114453661751
================================================================================
