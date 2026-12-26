using System;

namespace WellPaper.Services
{
    public sealed class DesktopWallpaperHost
    {
        private IntPtr _hostParent = IntPtr.Zero;
        private IntPtr _insertAfter = IntPtr.Zero;
        private bool _isRaisedDesktop;

        public bool IsAttached => _hostParent != IntPtr.Zero;

        public bool Attach(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero)
            {
                return false;
            }

            IntPtr progman = NativeMethods.FindWindow("Progman", "Program Manager");
            if (progman == IntPtr.Zero)
            {
                progman = NativeMethods.FindWindow("Progman", null);
            }

            if (progman == IntPtr.Zero)
            {
                return false;
            }

            // Trigger WorkerW creation behind desktop icons.
            NativeMethods.SendMessageTimeout(
                progman,
                NativeMethods.WM_SPAWN_WORKER,
                new IntPtr(0xD),
                new IntPtr(0x1),
                NativeMethods.SMTO_NORMAL,
                1000,
                out _);

            NativeMethods.SendMessageTimeout(
                progman,
                NativeMethods.WM_SPAWN_WORKER,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.SMTO_NORMAL,
                1000,
                out _);

            long progmanExStyle = NativeMethods.GetWindowLongPtr(progman, NativeMethods.GWL_EXSTYLE).ToInt64();
            IntPtr defViewInProgman = NativeMethods.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);

            // Windows 11 24H2+ / 26H2 "Raised Desktop":
            // Progman uses WS_EX_NOREDIRECTIONBITMAP and hosts SHELLDLL_DefView directly.
            if (defViewInProgman != IntPtr.Zero || (progmanExStyle & NativeMethods.WS_EX_NOREDIRECTIONBITMAP) != 0)
            {
                _isRaisedDesktop = true;
                _hostParent = progman;
                _insertAfter = defViewInProgman;

                long style = NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE).ToInt64();
                style &= ~(NativeMethods.WS_POPUP
                    | NativeMethods.WS_CAPTION
                    | NativeMethods.WS_THICKFRAME
                    | NativeMethods.WS_MINIMIZEBOX
                    | NativeMethods.WS_MAXIMIZEBOX
                    | NativeMethods.WS_SYSMENU);
                style |= NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE | NativeMethods.WS_CLIPSIBLINGS;
                NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE, new IntPtr(style));

                long exStyle = NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_EXSTYLE).ToInt64();
                exStyle &= ~NativeMethods.WS_EX_APPWINDOW;
                exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_LAYERED;
                NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));

                NativeMethods.SetLayeredWindowAttributes(windowHandle, 0, 255, NativeMethods.LWA_ALPHA);
                NativeMethods.SetParent(windowHandle, progman);

                UpdateBounds(windowHandle);
                return true;
            }

            // Classic Windows 10 / Windows 11 <= 23H2 WorkerW layout.
            IntPtr workerW = IntPtr.Zero;
            NativeMethods.EnumWindows((topHandle, _) =>
            {
                IntPtr shellView = NativeMethods.FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (shellView != IntPtr.Zero)
                {
                    workerW = NativeMethods.FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            if (workerW == IntPtr.Zero)
            {
                workerW = progman;
            }

            _isRaisedDesktop = false;
            _hostParent = workerW;
            _insertAfter = IntPtr.Zero;

            long classicStyle = NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE).ToInt64();
            classicStyle &= ~(NativeMethods.WS_POPUP
                | NativeMethods.WS_CAPTION
                | NativeMethods.WS_THICKFRAME
                | NativeMethods.WS_MINIMIZEBOX
                | NativeMethods.WS_MAXIMIZEBOX
                | NativeMethods.WS_SYSMENU);
            classicStyle |= NativeMethods.WS_CHILD | NativeMethods.WS_VISIBLE | NativeMethods.WS_CLIPSIBLINGS;
            NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE, new IntPtr(classicStyle));

            long classicExStyle = NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_EXSTYLE).ToInt64();
            classicExStyle &= ~NativeMethods.WS_EX_APPWINDOW;
            classicExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_EXSTYLE, new IntPtr(classicExStyle));

            NativeMethods.SetParent(windowHandle, workerW);

            UpdateBounds(windowHandle);
            return true;
        }

        public void UpdateBounds(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero || _hostParent == IntPtr.Zero)
            {
                return;
            }

            int width;
            int height;
            if (NativeMethods.GetWindowRect(_hostParent, out NativeMethods.RECT rect) && rect.Width > 0 && rect.Height > 0)
            {
                width = rect.Width;
                height = rect.Height;
            }
            else
            {
                width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            }

            uint flags = NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_FRAMECHANGED;
            if (_isRaisedDesktop && _insertAfter != IntPtr.Zero)
            {
                // Place directly below SHELLDLL_DefView so desktop icons remain visible and clickable above.
                NativeMethods.SetWindowPos(windowHandle, _insertAfter, 0, 0, width, height, flags);
            }
            else
            {
                NativeMethods.SetWindowPos(windowHandle, IntPtr.Zero, 0, 0, width, height, flags | NativeMethods.SWP_NOZORDER);
            }
        }

        public void Detach(IntPtr windowHandle)
        {
            if (windowHandle != IntPtr.Zero)
            {
                NativeMethods.SetParent(windowHandle, IntPtr.Zero);
            }

            _hostParent = IntPtr.Zero;
            _insertAfter = IntPtr.Zero;
            _isRaisedDesktop = false;

            // Refresh the desktop so no stale frame remains after exit.
            NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETDESKWALLPAPER, 0, null, NativeMethods.SPIF_SENDCHANGE);
        }
    }
}
