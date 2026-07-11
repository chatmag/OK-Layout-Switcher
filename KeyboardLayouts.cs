using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LayoutSwitcher;

/// <summary>Перечисляет клавиатурные раскладки, установленные в Windows.</summary>
internal static class KeyboardLayouts
{
    // nBuff=0 + нулевой указатель — возвращает количество установленных раскладок
    [DllImport("user32.dll", EntryPoint = "GetKeyboardLayoutList")]
    private static extern int GetKeyboardLayoutCount(int nBuff, IntPtr zero);

    [DllImport("user32.dll")]
    private static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);

    public record LayoutInfo(string KlId, string DisplayName);

    /// <summary>
    /// Перечисляет установленные раскладки с их НАСТОЯЩИМИ KLID
    /// (например "00020422" для «Ukrainian (Enhanced)», а не усечённый "00000422").
    ///
    /// Источник — реестр: <c>HKCU\Keyboard Layout\Preload</c> хранит порядок и
    /// идентификаторы загруженных раскладок, а <c>Substitutes</c> сопоставляет
    /// «виртуальные» идентификаторы (00010422) реальным KLID (00020422).
    /// Это нельзя получить из HKL: <see cref="GetKeyboardLayoutList"/> возвращает
    /// дескрипторы, в которых младшее слово — язык, а старшее — handle устройства,
    /// а не KLID, поэтому вариант раскладки (Enhanced) там теряется.
    /// </summary>
    public static List<LayoutInfo> GetInstalled()
    {
        var result = new List<LayoutInfo>();
        var seen   = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            // Карта подстановок: виртуальный KLID → реальный KLID
            var subst = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var sk = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Substitutes"))
                if (sk is not null)
                    foreach (var name in sk.GetValueNames())
                        if (sk.GetValue(name) is string real)
                            subst[name] = real;

            using var pk = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Preload");
            if (pk is not null)
                // Значения именованы "1", "2", … — сортируем по числу, чтобы сохранить порядок
                foreach (var name in SortedNumeric(pk.GetValueNames()))
                {
                    if (pk.GetValue(name) is not string raw || string.IsNullOrWhiteSpace(raw))
                        continue;
                    string klid = subst.TryGetValue(raw, out var real) ? real : raw;
                    if (!seen.Add(klid)) continue;
                    result.Add(new LayoutInfo(klid, GetLayoutName(klid)));
                }
        }
        catch { }

        // Запасной вариант: если реестр недоступен — старое поведение по HKL
        if (result.Count == 0)
        {
            int count = GetKeyboardLayoutCount(0, IntPtr.Zero);
            if (count <= 0) return result;

            var hkls = new IntPtr[count];
            GetKeyboardLayoutList(count, hkls);

            foreach (var hkl in hkls)
            {
                int    langId = (int)(hkl.ToInt64() & 0xFFFF);
                string klid   = langId.ToString("X8");
                if (!seen.Add(klid)) continue;
                result.Add(new LayoutInfo(klid, GetLayoutName(klid)));
            }
        }

        return result;
    }

    /// <summary>Сортирует имена значений Preload ("1", "2", "10", …) как числа.</summary>
    private static IEnumerable<string> SortedNumeric(string[] names)
    {
        Array.Sort(names, (a, b) =>
            (int.TryParse(a, out var ia) ? ia : int.MaxValue)
                .CompareTo(int.TryParse(b, out var ib) ? ib : int.MaxValue));
        return names;
    }

    public static HashSet<string> GetInstalledIds()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in GetInstalled()) set.Add(l.KlId);
        return set;
    }

    private static string GetLayoutName(string klid)
    {
        // Приоритет — реестр: там точное имя раскладки (например "United States-International")
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}");
            if (key?.GetValue("Layout Text") is string name) return name;
        }
        catch { }

        // Запасной вариант: DisplayName из CultureInfo по LANGID
        try
        {
            int langId = Convert.ToInt32(klid, 16) & 0xFFFF;
            return CultureInfo.GetCultureInfo(langId).DisplayName;
        }
        catch { }

        return klid;
    }
}
