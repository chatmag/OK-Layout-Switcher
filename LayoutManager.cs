using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace LayoutSwitcher;

/// <summary>
/// Переключает системную раскладку клавиатуры.
///
/// Есть два режима, в зависимости от приложения переднего плана:
///
/// 1. Обычные окна (в т.ч. Electron/Chrome — Claude, Teams):
///    после ActivateKeyboardLayout находим реально сфокусированное дочернее окно
///    через AttachThreadInput + GetFocus, и посылаем туда WM_INPUTLANGCHANGE
///    напрямую. Это обходит проблему, когда Chromium игнорирует смену на
///    "базовую" (английскую) раскладку при получении только WM_INPUTLANGCHANGEREQUEST.
///
/// 2. Клиенты удалённых сессий (VMware Horizon / RDP — см. <see cref="RemoteApps"/>):
///    шлём ТОЛЬКО штатный WM_INPUTLANGCHANGEREQUEST в окно клиента, без
///    AttachThreadInput и без прямого WM_INPUTLANGCHANGE. Клиент сам зеркалит
///    смену языка в сессию через "Extend local IME". Оба избегаемых приёма
///    несовместимы с Horizon: AttachThreadInput к его потоку сериализует очереди
///    ввода (зависание), а сырой WM_INPUTLANGCHANGE дерётся с IME-проксированием.
/// </summary>
public sealed class LayoutManager
{
    /// <summary>
    /// Имена процессов клиентов удалённых сессий (нижний регистр, без ".exe"),
    /// для которых применяется деликатный режим переключения.
    /// Задаётся из настроек; по умолчанию — VMware Horizon Client.
    /// </summary>
    public HashSet<string> RemoteApps { get; } =
        new(StringComparer.OrdinalIgnoreCase) { "vmware-view" };
    // ── Win32 ─────────────────────────────────────────────────────────────────

    private const uint KLF_ACTIVATE             = 0x00000001;
    private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
    private const uint WM_INPUTLANGCHANGE        = 0x0051;

    // Charset: 0 = ANSI (Latin), 204 = Russian/Ukrainian (Cyrillic)
    private const uint CHARSET_LATIN    = 0;
    private const uint CHARSET_CYRILLIC = 204;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);

    [DllImport("user32.dll")]
    private static extern bool ActivateKeyboardLayout(IntPtr hkl, uint Flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    [DllImport("user32.dll")]
    private static extern IntPtr GetFocus();

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    // ── публичный метод ───────────────────────────────────────────────────────

    /// <summary>
    /// Переключает раскладку.
    /// </summary>
    /// <param name="localeId">Строка вида "00000409" (EN), "00000419" (RU), "00000422" (UA).</param>
    public void SwitchTo(string localeId)
    {
        // 1. Загружаем/активируем раскладку для текущего потока
        IntPtr hkl = LoadKeyboardLayout(localeId, KLF_ACTIVATE);
        if (hkl == IntPtr.Zero) return;

        ActivateKeyboardLayout(hkl, 0);

        // 2. Определяем charset для сообщений
        IntPtr charset = localeId == "00000409"
            ? new IntPtr(CHARSET_LATIN)
            : new IntPtr(CHARSET_CYRILLIC);

        // 3. Находим окно переднего плана
        IntPtr foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero) return;

        // 4. Клиент удалённой сессии (Horizon/RDP) — деликатный режим:
        //    только штатный REQUEST в окно клиента, без AttachThreadInput и
        //    без прямого WM_INPUTLANGCHANGE (оба вызывают зависание сессии).
        if (IsRemoteApp(foreground))
        {
            PostMessage(foreground, WM_INPUTLANGCHANGEREQUEST, charset, hkl);
            return;
        }

        // 5. Обычное окно: находим реально сфокусированный контрол внутри процесса
        //    (в Electron это может быть вложенное CefBrowser окно)
        IntPtr focused = GetFocusedChildWindow(foreground);

        // 6. Шлём оба сообщения: REQUEST позволяет приложению отказаться,
        //    CHANGE — прямое уведомление о смене. Для Electron нужны оба.
        PostMessage(focused,     WM_INPUTLANGCHANGEREQUEST, charset, hkl);
        PostMessage(focused,     WM_INPUTLANGCHANGE,        charset, hkl);

        if (focused != foreground)
        {
            PostMessage(foreground, WM_INPUTLANGCHANGEREQUEST, charset, hkl);
            PostMessage(foreground, WM_INPUTLANGCHANGE,        charset, hkl);
        }
    }

    // ── вспомогательные методы ────────────────────────────────────────────────

    /// <summary>
    /// true, если процесс окна переднего плана входит в <see cref="RemoteApps"/>.
    /// </summary>
    private bool IsRemoteApp(IntPtr foreground)
    {
        try
        {
            GetWindowThreadProcessId(foreground, out uint pid);
            if (pid == 0) return false;
            using var p = System.Diagnostics.Process.GetProcessById((int)pid);
            return RemoteApps.Contains(p.ProcessName);
        }
        catch { return false; }
    }

    /// <summary>
    /// Возвращает дескриптор реально сфокусированного окна внутри процесса
    /// переднего плана, используя AttachThreadInput + GetFocus.
    /// </summary>
    private static IntPtr GetFocusedChildWindow(IntPtr foreground)
    {
        uint foregroundThread = GetWindowThreadProcessId(foreground, out _);
        uint currentThread    = GetCurrentThreadId();

        // Временно присоединяемся к потоку переднего плана
        bool attached = AttachThreadInput(currentThread, foregroundThread, true);
        IntPtr focused = GetFocus();
        if (attached) AttachThreadInput(currentThread, foregroundThread, false);

        return focused != IntPtr.Zero ? focused : foreground;
    }
}
