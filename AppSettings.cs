using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LayoutSwitcher;

public class LanguageSlot
{
    public string LocaleId { get; set; } = "";  // "00000409", "00000419", …
    public int    Vk       { get; set; } = 0;   // VK-код клавиши, 0 = не назначено
    public bool   Enabled  { get; set; } = false;
}

public class AppSettings
{
    public LanguageSlot[] Slots          { get; set; } = CreateDefaultSlots();
    public bool           StartupEnabled { get; set; } = false;

    /// <summary>
    /// Процессы клиентов удалённых сессий (имя без ".exe"), для которых раскладка
    /// переключается деликатно — только WM_INPUTLANGCHANGEREQUEST, чтобы клиент
    /// сам зеркалил язык в сессию и не зависал. По умолчанию: VMware Horizon
    /// (vmware-view), Windows Terminal (WindowsTerminal) и классический RDP (mstsc).
    /// </summary>
    public string[] RemoteAppProcesses { get; set; } = ["vmware-view", "WindowsTerminal", "mstsc"];

    public static LanguageSlot[] CreateDefaultSlots() =>
    [
        new() { LocaleId = "00000409", Vk = 0xA2, Enabled = true  },  // EN — Left Ctrl
        new() { LocaleId = "00000419", Vk = 0xA3, Enabled = true  },  // RU — Right Ctrl
        new() { LocaleId = "00000422", Vk = 0xA1, Enabled = true  },  // UA — Right Shift
        new() { LocaleId = "",         Vk = 0,    Enabled = false },   // пусто
    ];

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LayoutSwitcher", "settings.json");

    public bool IsFirstRun => !File.Exists(SettingsPath);

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var s = JsonSerializer.Deserialize<AppSettings>(json) ?? new();
                if (s.Slots is null || s.Slots.Length != 4)
                    s.Slots = CreateDefaultSlots();
                return s;
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    /// <summary>
    /// Сверяет слоты с установленными раскладками.
    ///
    /// Если точный KLID слота не установлен, но установлен ДРУГОЙ вариант того же
    /// языка (совпадает младшее слово — LANGID), слот мигрирует на установленный
    /// вариант. Это чинит случай, когда раньше хранился усечённый "00000422"
    /// (обычная украинская), а в системе стоит "00020422" (Ukrainian Enhanced):
    /// слот переключится на Enhanced вместо того, чтобы быть отключённым.
    /// Если ни одного варианта языка не установлено — слот отключается.
    /// </summary>
    /// <returns>true, если хоть один слот был изменён (мигрирован или отключён).</returns>
    public bool ReconcileLayouts(ISet<string> installedIds)
    {
        bool changed = false;
        foreach (var slot in Slots)
        {
            if (!slot.Enabled || string.IsNullOrEmpty(slot.LocaleId)) continue;
            if (installedIds.Contains(slot.LocaleId)) continue;

            string? variant = FindInstalledVariant(slot.LocaleId, installedIds);
            if (variant is not null) slot.LocaleId = variant;
            else                     slot.Enabled  = false;
            changed = true;
        }
        return changed;
    }

    /// <summary>Ищет установленный KLID с тем же LANGID (младшим словом), что у klid.</summary>
    private static string? FindInstalledVariant(string klid, ISet<string> installedIds)
    {
        if (!TryGetLangId(klid, out int lang)) return null;
        foreach (var id in installedIds)
            if (TryGetLangId(id, out int l) && l == lang)
                return id;
        return null;
    }

    private static bool TryGetLangId(string klid, out int langId)
    {
        langId = 0;
        try { langId = Convert.ToInt32(klid, 16) & 0xFFFF; return true; }
        catch { return false; }
    }
}
