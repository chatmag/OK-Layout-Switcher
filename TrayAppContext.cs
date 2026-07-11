using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LayoutSwitcher;

public sealed class TrayAppContext : ApplicationContext, IDisposable
{
    // ── поля ─────────────────────────────────────────────────────────────────

    private readonly AppSettings   _settings;
    private readonly LayoutManager _layout     = new();
    private readonly KeyboardHook  _hook       = new();
    private readonly NotifyIcon    _tray       = new();
    private readonly Dictionary<string, Icon> _icons = new(); // key = localeId

    private string _currentLocaleId = "";

    // Скрытый Control для маршалинга из callback WH_KEYBOARD_LL на UI message pump
    private readonly Control _marshaller = new();

    // Размер иконки трея зависит от DPI системы
    private static readonly int IconPx = SystemInformation.SmallIconSize.Width;

    // ── конструктор ───────────────────────────────────────────────────────────

    public TrayAppContext()
    {
        _settings = AppSettings.Load();
        bool firstRun = _settings.IsFirstRun; // зафиксировать до возможного Save
        // Сверка установленных раскладок + миграция KLID (00000422 → 00020422 и т.п.)
        if (_settings.ReconcileLayouts(KeyboardLayouts.GetInstalledIds()) && !firstRun)
            _settings.Save(); // не создаём файл на первом запуске, иначе пропадёт мастер настроек

        _ = _marshaller.Handle; // принудительно создать HWND на UI-потоке

        RebuildIcons();
        BuildTray();
        RefreshHookKeys();
        RefreshRemoteApps();

        _hook.SoloKeyPressed += OnSoloKey;

        // Начальный ярлык — первый активный слот
        foreach (var slot in _settings.Slots)
        {
            if (slot.Enabled && !string.IsNullOrEmpty(slot.LocaleId))
            {
                SetLocale(slot.LocaleId);
                break;
            }
        }

        if (_settings.IsFirstRun)
            ShowSettings();
    }

    // ── иконки ───────────────────────────────────────────────────────────────

    private void RebuildIcons()
    {
        foreach (var ic in _icons.Values) ic.Dispose();
        _icons.Clear();

        foreach (var slot in _settings.Slots)
            if (!string.IsNullOrEmpty(slot.LocaleId) && !_icons.ContainsKey(slot.LocaleId))
                _icons[slot.LocaleId] = BuildLocaleIcon(slot.LocaleId);

        _icons[""] = MakeSolidIcon("?", Color.FromArgb(100, 100, 100), Color.White);
    }

    private static Icon BuildLocaleIcon(string localeId)
    {
        var (label, bg) = GetLocaleStyle(localeId);
        return label == "UA" ? MakeUkraineFlagIcon() : MakeSolidIcon(label, bg, Color.White);
    }

    private static (string label, Color bg) GetLocaleStyle(string localeId)
    {
        try
        {
            int langId = Convert.ToInt32(localeId, 16) & 0xFFFF;

            // Украинский: ISO 639-1 = "uk", но отображаем "UA" как Windows
            if (langId == 0x0422) return ("UA", Color.FromArgb(0, 87, 183));

            string code = CultureInfo.GetCultureInfo(langId).TwoLetterISOLanguageName.ToUpper();
            Color bg = code switch
            {
                "EN" => Color.FromArgb(21, 101, 192),
                "RU" => Color.FromArgb(211, 47, 47),
                "DE" => Color.FromArgb(33, 33, 33),
                "FR" => Color.FromArgb(0, 35, 149),
                "PL" => Color.FromArgb(182, 0, 0),
                "BE" => Color.FromArgb(200, 70, 0),
                _    => Color.FromArgb(69, 90, 100),
            };
            return (code, bg);
        }
        catch { return ("?", Color.FromArgb(100, 100, 100)); }
    }

    private static Icon MakeSolidIcon(string text, Color bg, Color fg)
    {
        int sz = IconPx;
        using var bmp = new Bitmap(sz, sz, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode     = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            using var bgBrush = new SolidBrush(bg);
            g.FillRectangle(bgBrush, 0, 0, sz, sz);

            using var font  = new Font("Segoe UI", sz * 0.90f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(fg);
            using var sf    = new System.Drawing.StringFormat
            {
                Alignment     = System.Drawing.StringAlignment.Center,
                LineAlignment = System.Drawing.StringAlignment.Center,
            };
            g.DrawString(text, font, brush, new RectangleF(0, 0, sz, sz), sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    private static Icon MakeUkraineFlagIcon()
    {
        int sz = IconPx;
        using var bmp = new Bitmap(sz, sz, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode     = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            using var topBrush    = new SolidBrush(Color.FromArgb(0, 87, 183));
            using var bottomBrush = new SolidBrush(Color.FromArgb(255, 215, 0));
            g.FillRectangle(topBrush,    0, 0,      sz, sz / 2);
            g.FillRectangle(bottomBrush, 0, sz / 2, sz, sz / 2);

            using var font    = new Font("Segoe UI", sz * 0.90f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var sf      = new System.Drawing.StringFormat
            {
                Alignment     = System.Drawing.StringAlignment.Center,
                LineAlignment = System.Drawing.StringAlignment.Center,
            };
            // 4-направленный тёмный контур для читаемости на стыке синего/жёлтого
            using var outline = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
            var rect = new RectangleF(0, 0, sz, sz);
            g.DrawString("UA", font, outline, new RectangleF(-1, 0,  sz, sz), sf);
            g.DrawString("UA", font, outline, new RectangleF( 1, 0,  sz, sz), sf);
            g.DrawString("UA", font, outline, new RectangleF( 0, -1, sz, sz), sf);
            g.DrawString("UA", font, outline, new RectangleF( 0,  1, sz, sz), sf);
            g.DrawString("UA", font, Brushes.White, rect, sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    // ── трей ─────────────────────────────────────────────────────────────────

    private void BuildTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings…", null, (_, _) => ShowSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Exit());

        _tray.ContextMenuStrip = menu;
        _tray.Icon             = _icons[""];
        _tray.Text             = "OK Layout Switcher";
        _tray.Visible          = true;
        _tray.DoubleClick     += (_, _) => ShowSettings();
    }

    private void SetLocale(string localeId)
    {
        _currentLocaleId = localeId;
        var (label, _)   = GetLocaleStyle(localeId);
        _tray.Icon       = _icons.TryGetValue(localeId, out var ic) ? ic : _icons[""];
        _tray.Text       = $"OK Layout Switcher — {label}";
    }

    // ── переключение раскладки ────────────────────────────────────────────────

    private void OnSoloKey(int vk)
    {
        // Callback WH_KEYBOARD_LL держит поток raw-input — откладываем работу на UI pump
        try
        {
            _marshaller.BeginInvoke((Action)(() =>
            {
                try
                {
                    foreach (var slot in _settings.Slots)
                    {
                        if (slot.Enabled && slot.Vk == vk && !string.IsNullOrEmpty(slot.LocaleId))
                        {
                            _layout.SwitchTo(slot.LocaleId);
                            SetLocale(slot.LocaleId);
                            break;
                        }
                    }
                }
                catch { }
            }));
        }
        catch { }
    }

    // ── хук ──────────────────────────────────────────────────────────────────

    private void RefreshHookKeys()
    {
        _hook.WatchedKeys.Clear();
        foreach (var slot in _settings.Slots)
            if (slot.Enabled && slot.Vk != 0)
                _hook.WatchedKeys.Add(slot.Vk);
    }

    private void RefreshRemoteApps()
    {
        _layout.RemoteApps.Clear();
        foreach (var name in _settings.RemoteAppProcesses ?? [])
            if (!string.IsNullOrWhiteSpace(name))
                _layout.RemoteApps.Add(name.Trim());
    }

    // ── настройки ────────────────────────────────────────────────────────────

    private void ShowSettings()
    {
        using var form = new SettingsForm(_settings, _hook);
        if (form.ShowDialog() == DialogResult.OK)
        {
            _settings.Save();
            RebuildIcons();
            RefreshHookKeys();
            RefreshRemoteApps();
            ApplyStartup(_settings.StartupEnabled);

            // Если текущая раскладка стала неактивной — переключиться на первую активную
            bool currentStillEnabled = Array.Exists(_settings.Slots,
                s => s.Enabled && s.LocaleId == _currentLocaleId);
            if (!currentStillEnabled)
            {
                _currentLocaleId = "";
                foreach (var slot in _settings.Slots)
                    if (slot.Enabled && !string.IsNullOrEmpty(slot.LocaleId))
                    { _currentLocaleId = slot.LocaleId; break; }
            }
            SetLocale(_currentLocaleId);
        }
    }

    private static void ApplyStartup(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (enable)
            key?.SetValue("LayoutSwitcher", Application.ExecutablePath);
        else
            key?.DeleteValue("LayoutSwitcher", throwOnMissingValue: false);
    }

    // ── выход ─────────────────────────────────────────────────────────────────

    private void Exit()
    {
        _tray.Visible = false;
        _hook.Dispose();
        Application.Exit();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tray.Dispose();
            _hook.Dispose();
            _marshaller.Dispose();
            foreach (var ic in _icons.Values) ic.Dispose();
        }
        base.Dispose(disposing);
    }
}
