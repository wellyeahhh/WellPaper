using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace WellPaper.Services
{
    public sealed class FullscreenMonitorService : IDisposable
    {
        private static readonly HashSet<string> IgnoredClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "NotifyIconOverflowWindow",
            "MultitaskingViewFrame",
            "TaskListThumbnailWnd"
        };

        private readonly Timer _timer;
        private readonly uint _currentProcessId;
        private bool _isEnabled;
        private bool _lastFullscreenState;
        private bool _disposed;

        public event Action<bool>? FullscreenStateChanged;

        public bool IsFullscreen => _lastFullscreenState;

        public FullscreenMonitorService(bool initialEnabled)
        {
            _isEnabled = initialEnabled;
            _currentProcessId = (uint)Environment.ProcessId;
            _timer = new Timer(OnTick, null, Timeout.Infinite, Timeout.Infinite);
            UpdateTimer();
        }

        public void SetEnabled(bool enabled)
        {
            if (_disposed || _isEnabled == enabled)
            {
                return;
            }

            _isEnabled = enabled;
            if (!enabled && _lastFullscreenState)
            {
                _lastFullscreenState = false;
                FullscreenStateChanged?.Invoke(false);
            }

            UpdateTimer();
        }

        private void UpdateTimer()
        {
            if (_disposed)
            {
                return;
            }

            if (_isEnabled)
            {
                _timer.Change(TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(1000));
            }
            else
            {
                _timer.Change(Timeout.Infinite, Timeout.Infinite);
            }
        }

        private void OnTick(object? state)
        {
            if (_disposed || !_isEnabled)
            {
                return;
            }

            bool detected = DetectFullscreen();
            if (detected != _lastFullscreenState)
            {
                _lastFullscreenState = detected;
                FullscreenStateChanged?.Invoke(detected);
            }
        }

        private bool DetectFullscreen()
        {
            try
            {
                if (NativeMethods.SHQueryUserNotificationState(out NativeMethods.QUERY_USER_NOTIFICATION_STATE notificationState) == 0
                    && notificationState == NativeMethods.QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN)
                {
                    return true;
                }

                IntPtr foreground = NativeMethods.GetForegroundWindow();
                if (foreground == IntPtr.Zero || !NativeMethods.IsWindowVisible(foreground) || NativeMethods.IsIconic(foreground))
                {
                    return false;
                }

                NativeMethods.GetWindowThreadProcessId(foreground, out uint pid);
                if (pid == _currentProcessId)
                {
                    return false;
                }

                var classNameBuffer = new StringBuilder(256);
                if (NativeMethods.GetClassName(foreground, classNameBuffer, classNameBuffer.Capacity) > 0
                    && IgnoredClasses.Contains(classNameBuffer.ToString()))
                {
                    return false;
                }

                long style = NativeMethods.GetWindowLongPtr(foreground, NativeMethods.GWL_STYLE).ToInt64();
                // Ignore regular maximized desktop windows with a standard title bar.
                if (NativeMethods.IsZoomed(foreground) && (style & NativeMethods.WS_CAPTION) == NativeMethods.WS_CAPTION)
                {
                    return false;
                }

                NativeMethods.RECT windowRect;
                int hr = NativeMethods.DwmGetWindowAttribute(
                    foreground,
                    NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
                    out windowRect,
                    Marshal.SizeOf<NativeMethods.RECT>());
                if (hr != 0)
                {
                    if (!NativeMethods.GetWindowRect(foreground, out windowRect))
                    {
                        return false;
                    }
                }

                IntPtr monitor = NativeMethods.MonitorFromWindow(foreground, NativeMethods.MONITOR_DEFAULTTONEAREST);
                if (monitor == IntPtr.Zero)
                {
                    return false;
                }

                var monitorInfo = new NativeMethods.MONITORINFO
                {
                    cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>()
                };
                if (!NativeMethods.GetMonitorInfo(monitor, ref monitorInfo))
                {
                    return false;
                }

                NativeMethods.RECT monitorRect = monitorInfo.rcMonitor;
                const int tolerance = 2;

                return windowRect.Left <= monitorRect.Left + tolerance
                    && windowRect.Top <= monitorRect.Top + tolerance
                    && windowRect.Right >= monitorRect.Right - tolerance
                    && windowRect.Bottom >= monitorRect.Bottom - tolerance;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _timer.Dispose();
        }
    }
}
