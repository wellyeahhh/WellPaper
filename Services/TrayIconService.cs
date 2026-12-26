using System;
using System.IO;
using System.Windows;
using System.Windows.Resources;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace WellPaper.Services
{
    public sealed class TrayIconService : IDisposable
    {
        private readonly WinForms.NotifyIcon _notifyIcon;
        private readonly WinForms.ContextMenuStrip _contextMenu;
        private readonly WinForms.ToolStripMenuItem _togglePauseItem;
        private readonly Drawing.Icon _trayIcon;
        private readonly Drawing.Font _boldFont;
        private bool _disposed;

        public TrayIconService(Action onOpenMainWindow, Action onTogglePause, Action onExit)
        {
            _trayIcon = LoadTrayIcon();
            _contextMenu = new WinForms.ContextMenuStrip();
            _boldFont = new Drawing.Font(_contextMenu.Font, Drawing.FontStyle.Bold);

            var openItem = new WinForms.ToolStripMenuItem("Открыть WellPaper")
            {
                Font = _boldFont
            };
            openItem.Click += (_, _) => onOpenMainWindow();

            _togglePauseItem = new WinForms.ToolStripMenuItem("Пауза");
            _togglePauseItem.Click += (_, _) => onTogglePause();

            var exitItem = new WinForms.ToolStripMenuItem("Выход");
            exitItem.Click += (_, _) => onExit();

            _contextMenu.Items.Add(openItem);
            _contextMenu.Items.Add(new WinForms.ToolStripSeparator());
            _contextMenu.Items.Add(_togglePauseItem);
            _contextMenu.Items.Add(new WinForms.ToolStripSeparator());
            _contextMenu.Items.Add(exitItem);

            _notifyIcon = new WinForms.NotifyIcon
            {
                Icon = _trayIcon,
                Text = "WellPaper — Живые обои",
                ContextMenuStrip = _contextMenu,
                Visible = true
            };

            _notifyIcon.MouseClick += (_, e) =>
            {
                if (e.Button == WinForms.MouseButtons.Left)
                {
                    onOpenMainWindow();
                }
            };
            _notifyIcon.DoubleClick += (_, _) => onOpenMainWindow();
        }

        public void UpdateStatus(bool isManuallyPaused, string statusLabel)
        {
            if (_disposed)
            {
                return;
            }

            _togglePauseItem.Text = isManuallyPaused ? "Продолжить" : "Пауза";

            string tooltip = $"WellPaper — {statusLabel}";
            if (tooltip.Length > 63)
            {
                tooltip = tooltip.Substring(0, 63);
            }

            _notifyIcon.Text = tooltip;
        }

        private static Drawing.Icon LoadTrayIcon()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute);
                StreamResourceInfo? resourceInfo = Application.GetResourceStream(uri);
                if (resourceInfo?.Stream != null)
                {
                    using Stream stream = resourceInfo.Stream;
                    return new Drawing.Icon(stream, WinForms.SystemInformation.SmallIconSize);
                }
            }
            catch
            {
                // Fall back to the executable's embedded icon below.
            }

            try
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
                {
                    Drawing.Icon? extracted = Drawing.Icon.ExtractAssociatedIcon(exePath);
                    if (extracted != null)
                    {
                        return extracted;
                    }
                }
            }
            catch
            {
                // Ignore fallback failure and use system default icon.
            }

            return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            _boldFont.Dispose();
            _trayIcon.Dispose();
        }
    }
}
