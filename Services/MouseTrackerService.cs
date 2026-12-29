using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace WellPaper.Services
{
    public sealed class MouseTrackerService : IDisposable
    {
        private const int VK_LBUTTON = 0x01;
        private const int SM_XVIRTUALSCREEN = 76;
        private const int SM_YVIRTUALSCREEN = 77;
        private const int SM_CXVIRTUALSCREEN = 78;
        private const int SM_CYVIRTUALSCREEN = 79;
        private const double MoveEpsilon = 0.0005;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private readonly DispatcherTimer _timer;
        private readonly Func<IntPtr> _getTargetHwnd;
        private readonly Action<string> _postJsonMessage;

        private double _lastX = double.NaN;
        private double _lastY = double.NaN;
        private bool _wasLeftDown;

        public bool IsRunning => _timer.IsEnabled;

        public MouseTrackerService(
            Dispatcher dispatcher,
            Func<IntPtr> getTargetHwnd,
            Action<string> postJsonMessage)
        {
            _getTargetHwnd = getTargetHwnd;
            _postJsonMessage = postJsonMessage;
            _timer = new DispatcherTimer(DispatcherPriority.Input, dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(18)
            };
            _timer.Tick += OnTick;
        }

        public void Start()
        {
            if (_timer.IsEnabled)
            {
                return;
            }

            _lastX = double.NaN;
            _lastY = double.NaN;
            // Capture current LMB state so clicking a Library card does not trigger a spurious click.
            _wasLeftDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
            _timer.Start();
        }

        public void Stop()
        {
            if (_timer.IsEnabled)
            {
                _timer.Stop();
            }

            _wasLeftDown = false;
        }

        private void OnTick(object? sender, EventArgs e)
        {
            try
            {
                if (!GetCursorPos(out POINT pt))
                {
                    return;
                }

                int left;
                int top;
                int width;
                int height;

                IntPtr hwnd = _getTargetHwnd();
                if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out RECT rect)
                    && rect.Right > rect.Left && rect.Bottom > rect.Top)
                {
                    left = rect.Left;
                    top = rect.Top;
                    width = rect.Right - rect.Left;
                    height = rect.Bottom - rect.Top;
                }
                else
                {
                    left = GetSystemMetrics(SM_XVIRTUALSCREEN);
                    top = GetSystemMetrics(SM_YVIRTUALSCREEN);
                    width = GetSystemMetrics(SM_CXVIRTUALSCREEN);
                    height = GetSystemMetrics(SM_CYVIRTUALSCREEN);
                }

                if (width <= 0 || height <= 0)
                {
                    return;
                }

                double nx = Math.Clamp((pt.X - left) / (double)width, 0.0, 1.0);
                double ny = Math.Clamp((pt.Y - top) / (double)height, 0.0, 1.0);

                bool isLeftDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
                bool clicked = isLeftDown && !_wasLeftDown;
                _wasLeftDown = isLeftDown;

                bool moved = double.IsNaN(_lastX)
                    || Math.Abs(nx - _lastX) >= MoveEpsilon
                    || Math.Abs(ny - _lastY) >= MoveEpsilon;

                if (!moved && !clicked)
                {
                    return;
                }

                _lastX = nx;
                _lastY = ny;

                string json = string.Format(
                    CultureInfo.InvariantCulture,
                    "{{\"type\":\"mouse\",\"x\":{0:0.####},\"y\":{1:0.####},\"clicked\":{2}}}",
                    nx,
                    ny,
                    clicked ? "true" : "false");

                _postJsonMessage(json);
            }
            catch
            {
                // Ignore transient WinAPI or WebView2 message errors.
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
