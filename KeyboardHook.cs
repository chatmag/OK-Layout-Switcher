using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace LayoutSwitcher;

/// <summary>
/// Глобальный хук клавиатуры (WH_KEYBOARD_LL).
/// Определяет "одиночное" нажатие клавиши (без других клавиш в комбинации)
/// и инициирует переключение раскладки.
///
/// Хук НИЧЕГО не подавляет и не инжектирует у отслеживаемых клавиш — он только
/// наблюдает. Это критично для удалённых сессий (VMware Horizon / RDP):
/// синтетические (инжектированные) события не форвардятся в сессию, а подавленный
/// keyup оставляет "залипший" модификатор в удалёнке и ломает Ctrl+C / Ctrl+V.
/// Одиночное нажатие модификатора (Ctrl/Shift) само по себе безвредно для
/// приложений, поэтому пропускаем его насквозь целиком.
/// </summary>
public sealed class KeyboardHook : IDisposable
{
    // ── Win32 ─────────────────────────────────────────────────────────────────

    private const int  WH_KEYBOARD_LL  = 13;
    private const int  WM_KEYDOWN      = 0x0100;
    private const int  WM_KEYUP        = 0x0101;
    private const int  WM_SYSKEYDOWN   = 0x0104;
    private const int  WM_SYSKEYUP     = 0x0105;

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint   vkCode;
        public uint   scanCode;
        public uint   flags;
        public uint   time;
        public UIntPtr dwExtraInfo;
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")] static extern bool   UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);

    // ── публичный интерфейс ───────────────────────────────────────────────────

    /// <summary>Клавиши, за которыми следим (VK-коды).</summary>
    public HashSet<int> WatchedKeys { get; } = new();

    /// <summary>
    /// Если установлен — следующее нажатие попадёт сюда (режим захвата для настроек).
    /// </summary>
    public Action<int>? CaptureNextKey { get; set; }

    /// <summary>Срабатывает при одиночном нажатии одной из WatchedKeys.</summary>
    public event Action<int>? SoloKeyPressed;

    // ── состояние ─────────────────────────────────────────────────────────────

    private readonly LowLevelKeyboardProc _proc;   // не дать GC собрать делегат
    private IntPtr _hookId = IntPtr.Zero;

    private int  _watchedDown  = 0;     // VK отслеживаемой нажатой клавиши (0 = нет)
    private bool _comboDetected = false; // была ли комбинация пока клавиша зажата

    // ── конструктор / Dispose ─────────────────────────────────────────────────

    public KeyboardHook()
    {
        _proc   = HookCallback;
        _hookId = Install();
    }

    private IntPtr Install()
    {
        using var proc = System.Diagnostics.Process.GetCurrentProcess();
        using var mod  = proc.MainModule!;
        return SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(mod.ModuleName), 0);
    }

    public void Dispose()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    // ── callback ──────────────────────────────────────────────────────────────

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // Любое исключение, вылетевшее в native call-site хука, убивает процесс.
        try
        {
            if (nCode < 0) return CallNextHookEx(_hookId, nCode, wParam, lParam);

            var ks    = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int vk    = (int)ks.vkCode;
            bool down = wParam == WM_KEYDOWN || wParam == WM_SYSKEYDOWN;
            bool up   = wParam == WM_KEYUP   || wParam == WM_SYSKEYUP;

            // ── режим захвата (настройки) ──────────────────────────────────────
            if (CaptureNextKey is { } capture && down)
            {
                CaptureNextKey = null;
                try { capture(vk); } catch { }
                return new IntPtr(1); // подавить
            }

            // ── основная логика одиночного нажатия ────────────────────────────
            //
            // Хук ТОЛЬКО наблюдает — ничего не подавляет и не инжектирует.
            // watched-клавиша проходит насквозь целиком (down и up), поэтому:
            //   • все комбо (Ctrl+C, Ctrl+V и т.д.) работают естественно;
            //   • в удалённой сессии (Horizon/RDP) не остаётся "залипшего"
            //     модификатора — туда уходит честная пара down+up.
            // При одиночном нажатии (watched нажата и отпущена без других клавиш)
            // лишь поднимаем SoloKeyPressed для смены раскладки.
            if (down && WatchedKeys.Contains(vk) && _watchedDown == 0)
            {
                _watchedDown   = vk;
                _comboDetected = false;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            if (down && _watchedDown != 0 && vk != _watchedDown)
            {
                _comboDetected = true;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            if (up && vk == _watchedDown)
            {
                _watchedDown = 0;
                if (!_comboDetected)
                {
                    // Одиночное нажатие. SoloKeyPressed.Invoke здесь безопасен:
                    // TrayAppContext.OnSoloKey немедленно выходит через BeginInvoke,
                    // не блокируя LL-хук.
                    try { SoloKeyPressed?.Invoke(vk); } catch { }
                }
                // keyup в любом случае проходит насквозь — ничего не подавляем.
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }
        catch
        {
            // Никогда не пробрасываем исключение из native callback — это аварийное завершение процесса.
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }
    }
}
