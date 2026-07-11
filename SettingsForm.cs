using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace LayoutSwitcher;

/// <summary>Диалог настроек: 4 слота раскладок, автозагрузка, донат-карта.</summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings  _settings;
    private readonly KeyboardHook _hook;

    // Рабочие копии слотов — применяются к _settings только при нажатии OK
    private readonly LanguageSlot[] _working;

    private readonly ComboBox[] _combos  = new ComboBox[4];
    private readonly Button[]   _btnKeys = new Button[4];
    private readonly CheckBox[] _chkUse  = new CheckBox[4];
    private readonly CheckBox   _chkStartup;
    private readonly ToolTip    _tooltip = new() { AutoPopDelay = 2000 };

    private readonly List<KeyboardLayouts.LayoutInfo> _layouts;

    // ── конструктор ───────────────────────────────────────────────────────────

    public SettingsForm(AppSettings settings, KeyboardHook hook)
    {
        _settings = settings;
        _hook     = hook;
        _layouts  = KeyboardLayouts.GetInstalled();

        _working = Array.ConvertAll(settings.Slots, s => new LanguageSlot
        {
            LocaleId = s.LocaleId,
            Vk       = s.Vk,
            Enabled  = s.Enabled,
        });

        Text            = "OK Layout Switcher — Settings";
        ClientSize      = new Size(540, 368);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        Font            = new Font("Segoe UI", 9f);
        AutoScaleMode   = AutoScaleMode.Dpi;

        // ── заголовки колонок ─────────────────────────────────────────────────

        MakeColHeader("Layout", 20,  12, 240);
        MakeColHeader("Key",   270,  12, 185);
        MakeColHeader("Use",   458,  12,  60, ContentAlignment.MiddleCenter);

        // ── 4 строки слотов ───────────────────────────────────────────────────

        int[] rowY = [40, 85, 130, 175];
        for (int i = 0; i < 4; i++)
            BuildSlotRow(i, rowY[i]);

        // ── разделитель ───────────────────────────────────────────────────────

        Controls.Add(new Panel
        {
            BackColor = Color.LightGray,
            Location  = new Point(20, 218),
            Size      = new Size(500, 1),
        });

        // ── автозагрузка ──────────────────────────────────────────────────────

        _chkStartup = new CheckBox
        {
            Text     = "Run at Windows startup",
            Location = new Point(20, 230),
            AutoSize = true,
            Checked  = settings.StartupEnabled,
        };
        Controls.Add(_chkStartup);

        // ── OK / Cancel ───────────────────────────────────────────────────────

        var btnOk = new Button
        {
            Text         = "OK",
            Location     = new Point(330, 270),
            Size         = new Size(95, 32),
            DialogResult = DialogResult.OK,
        };
        btnOk.Click += (_, _) => Apply();

        var btnCancel = new Button
        {
            Text         = "Cancel",
            Location     = new Point(435, 270),
            Size         = new Size(95, 32),
            DialogResult = DialogResult.Cancel,
        };
        Controls.AddRange(new Control[] { btnOk, btnCancel });
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        // ── подвал: версия + копирайт ─────────────────────────────────────────

        const string AuthorEmail = "chatmag@gmail.com";
        var footer = new FlowLayoutPanel
        {
            Location  = new Point(20, 315),
            Size      = new Size(500, 22),
            AutoSize  = false,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents  = false,
        };

        footer.Controls.Add(new Label
        {
            Text      = $"v{AppVersion}   © Yarovyi Serhii   ",
            Font      = new Font("Segoe UI", 8f),
            ForeColor = Color.Gray,
            AutoSize  = true,
            TextAlign = ContentAlignment.MiddleLeft,
        });

        var emailLink = new LinkLabel
        {
            Text      = AuthorEmail,
            Font      = new Font("Segoe UI", 8f),
            AutoSize  = true,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        emailLink.LinkClicked += (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                { FileName = $"mailto:{AuthorEmail}", UseShellExecute = true }); }
            catch { }
        };
        footer.Controls.Add(emailLink);

        Controls.Add(footer);

        // ── донат-карта: кликабельная ссылка, копирует номер в буфер ──────────

        const string CardNumber = "4441114453661751";
        var donat = new LinkLabel
        {
            Text      = $"Donat card: {CardNumber}",
            Font      = new Font("Segoe UI", 8f),
            Location  = new Point(20, 340),
            Size      = new Size(500, 18),
            TextAlign = ContentAlignment.MiddleCenter,
        };
        donat.LinkClicked += (_, _) =>
        {
            try { Clipboard.SetText(CardNumber); } catch { }
            _tooltip.Show("Copied to clipboard!", this,
                donat.Left + donat.Width / 2 - 60,
                donat.Top - 28,
                2000);
        };
        Controls.Add(donat);
    }

    // ── строка слота ─────────────────────────────────────────────────────────

    private void BuildSlotRow(int idx, int y)
    {
        var slot = _working[idx];

        // ComboBox: список установленных раскладок
        var combo = new ComboBox
        {
            Location      = new Point(20, y),
            Size          = new Size(240, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        combo.Items.Add(new LayoutItem("", "(not assigned)"));
        foreach (var li in _layouts)
            combo.Items.Add(new LayoutItem(li.KlId, li.DisplayName));

        combo.SelectedIndex = 0;
        for (int j = 0; j < combo.Items.Count; j++)
        {
            if (combo.Items[j] is LayoutItem li &&
                string.Equals(li.KlId, slot.LocaleId, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedIndex = j;
                break;
            }
        }
        combo.SelectedIndexChanged += (_, _) =>
        {
            if (combo.SelectedItem is LayoutItem li)
                _working[idx].LocaleId = li.KlId;
        };
        _combos[idx] = combo;
        Controls.Add(combo);

        // Кнопка назначения клавиши
        var btn = new Button
        {
            Text     = VkName(slot.Vk),
            Location = new Point(270, y),
            Size     = new Size(185, 28),
        };
        btn.Click += (_, _) =>
        {
            using var dlg = new KeyCaptureForm(_hook);
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.CapturedVk != 0)
            {
                _working[idx].Vk = dlg.CapturedVk;
                btn.Text = VkName(dlg.CapturedVk);
            }
        };
        _btnKeys[idx] = btn;
        Controls.Add(btn);

        // Галочка "Use"
        var chk = new CheckBox
        {
            Checked  = slot.Enabled,
            Location = new Point(468, y + 5),
            Size     = new Size(18, 18),
        };
        chk.CheckedChanged += (_, _) => _working[idx].Enabled = chk.Checked;
        _chkUse[idx] = chk;
        Controls.Add(chk);
    }

    // ── применение ───────────────────────────────────────────────────────────

    private void Apply()
    {
        for (int i = 0; i < 4; i++)
            _settings.Slots[i] = _working[i];
        _settings.StartupEnabled = _chkStartup.Checked;
    }

    // ── вспомогательные ──────────────────────────────────────────────────────

    private void MakeColHeader(string text, int x, int y, int width,
        ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        Controls.Add(new Label
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(width, 18),
            ForeColor = Color.FromArgb(80, 80, 80),
            Font      = new Font("Segoe UI", 8f),
            TextAlign = align,
        });
    }

    private static string VkName(int vk) => vk switch
    {
        0    => "(unassigned)",
        0xA0 => "Left Shift",
        0xA1 => "Right Shift",
        0xA2 => "Left Ctrl",
        0xA3 => "Right Ctrl",
        0xA4 => "Left Alt",
        0xA5 => "Right Alt",
        0x14 => "Caps Lock",
        0x13 => "Pause",
        0x91 => "Scroll Lock",
        _    => $"VK 0x{vk:X2}",
    };

    private static string AppVersion =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    private record LayoutItem(string KlId, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }
}

// ── форма захвата клавиши ─────────────────────────────────────────────────────

internal sealed class KeyCaptureForm : Form
{
    public int CapturedVk { get; private set; }

    private readonly KeyboardHook _hook;

    public KeyCaptureForm(KeyboardHook hook)
    {
        _hook           = hook;
        Text            = "Assign key";
        Size            = new Size(300, 110);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox     = false;
        MinimizeBox     = false;
        StartPosition   = FormStartPosition.CenterParent;
        Font            = new Font("Segoe UI", 9f);

        Controls.Add(new Label
        {
            Text      = "Press a key to assign.\nEscape to cancel.",
            Dock      = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
        });

        Shown += (_, _) =>
        {
            _hook.CaptureNextKey = vk =>
            {
                if (vk == 0x1B) // Escape
                    Invoke(() => { DialogResult = DialogResult.Cancel; Close(); });
                else
                {
                    CapturedVk = vk;
                    Invoke(() => { DialogResult = DialogResult.OK; Close(); });
                }
            };
        };

        FormClosed += (_, _) => _hook.CaptureNextKey = null;
    }
}
