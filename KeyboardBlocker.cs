using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CleanKeys;

/// <summary>
/// Owns a low-level Windows keyboard hook that can temporarily swallow keyboard events.
/// </summary>
internal sealed class KeyboardBlocker : IDisposable
{
    private const int WhKeyboardLl = 13;

    private readonly object _syncRoot = new();
    private readonly LowLevelKeyboardProc _hookCallback;
    private IntPtr _hookHandle;
    private bool _isBlocking;
    private bool _isDisposed;

    public KeyboardBlocker()
    {
        // Keeping this delegate in a field prevents it from being garbage collected
        // while native Windows code still holds the callback pointer.
        _hookCallback = HookCallback;
    }

    /// <summary>
    /// Gets whether keyboard events are currently being swallowed.
    /// </summary>
    public bool IsBlocking => Volatile.Read(ref _isBlocking);

    /// <summary>
    /// Installs the keyboard hook and starts blocking input. Repeated calls are safe.
    /// </summary>
    /// <exception cref="Win32Exception">Thrown when Windows cannot install the hook.</exception>
    public void StartBlocking()
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_hookHandle != IntPtr.Zero)
            {
                Volatile.Write(ref _isBlocking, true);
                return;
            }

            IntPtr moduleHandle = IntPtr.Zero;

            using (Process currentProcess = Process.GetCurrentProcess())
            using (ProcessModule? currentModule = currentProcess.MainModule)
            {
                if (currentModule is not null)
                {
                    moduleHandle = GetModuleHandle(currentModule.ModuleName);
                }
            }

            _hookHandle = SetWindowsHookEx(
                WhKeyboardLl,
                _hookCallback,
                moduleHandle,
                0);

            if (_hookHandle == IntPtr.Zero)
            {
                int errorCode = Marshal.GetLastWin32Error();
                Volatile.Write(ref _isBlocking, false);
                throw new Win32Exception(errorCode, "Windows could not install the keyboard hook.");
            }

            Volatile.Write(ref _isBlocking, true);
        }
    }

    /// <summary>
    /// Stops blocking input and removes the keyboard hook. Repeated calls are safe.
    /// </summary>
    public void StopBlocking()
    {
        lock (_syncRoot)
        {
            // Disable swallowing first. Even if native cleanup reports an error,
            // any callback still in flight immediately passes input through.
            Volatile.Write(ref _isBlocking, false);

            if (_hookHandle == IntPtr.Zero)
            {
                return;
            }

            IntPtr hookToRemove = _hookHandle;
            _hookHandle = IntPtr.Zero;

            if (!UnhookWindowsHookEx(hookToRemove))
            {
                Debug.WriteLine(
                    $"CleanKeys: UnhookWindowsHookEx failed with error {Marshal.GetLastWin32Error()}.");
            }
        }
    }

    /// <summary>
    /// Removes the native hook and releases this instance.
    /// </summary>
    public void Dispose()
    {
        lock (_syncRoot)
        {
            if (_isDisposed)
            {
                return;
            }

            StopBlocking();
            _isDisposed = true;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // Ctrl + Alt + Delete cannot and should not be blocked because Windows handles
        // it on the secure desktop. Elevated windows may also receive input unless
        // CleanKeys is running at the same integrity level; elevation is never forced.
        //
        // This callback deliberately does not read, interpret, store, or log key data.
        if (nCode >= 0 && IsBlocking)
        {
            return new IntPtr(1);
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        LowLevelKeyboardProc hookProcedure,
        IntPtr moduleHandle,
        uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hookHandle);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hookHandle,
        int nCode,
        IntPtr wParam,
        IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
