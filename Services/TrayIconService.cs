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
        private readonly WinForms.ToolStripMenuItem _openItem;
        private readonly WinForms.ToolStripMenuItem _togglePauseItem;
        private readonly WinForms.ToolStripMenuItem _exitItem;
        private readonly Drawing.Icon _trayIcon;
        private readonly Drawing.Font _boldFont;
        private bool _isManuallyPaused;
        private string _statusLabel = string.Empty;
        private bool _disposed;

        public TrayIconService(Action onOpenMainWindow, Action onTogglePause, Action onExit)
        {
            _trayIcon = LoadTrayIcon();
            _contextMenu = new WinForms.ContextMenuStrip();
            _boldFont = new Drawing.Font(_contextMenu.Font, Drawing.FontStyle.Bold);

            _openItem = new WinForms.ToolStripMenuItem(LocalizationService.Get("Str_Tray_Open"))
            {
                Font = _boldFont
            };
            _openItem.Click += (_, _) => onOpenMainWindow();

            _togglePauseItem = new WinForms.ToolStripMenuItem(LocalizationService.Get("Str_Tray_Pause"));
            _togglePauseItem.Click += (_, _) => onTogglePause();

            _exitItem = new WinForms.ToolStripMenuItem(LocalizationService.Get("Str_Tray_Exit"));
            _exitItem.Click += (_, _) => onExit();

            _contextMenu.Items.Add(_openItem);
            _contextMenu.Items.Add(new WinForms.ToolStripSeparator());
            _contextMenu.Items.Add(_togglePauseItem);
            _contextMenu.Items.Add(new WinForms.ToolStripSeparator());
            _contextMenu.Items.Add(_exitItem);

            _statusLabel = LocalizationService.Get("Str_Status_LiveWallpapers");
            _notifyIcon = new WinForms.NotifyIcon
            {
                Icon = _trayIcon,
                Text = FormatTooltip(_statusLabel),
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

            _isManuallyPaused = isManuallyPaused;
            _statusLabel = statusLabel;
            RefreshLocalization();
        }

        public void RefreshLocalization()
        {
            if (_disposed)
            {
                return;
            }

            _openItem.Text = LocalizationService.Get("Str_Tray_Open");
            _togglePauseItem.Text = _isManuallyPaused
                ? LocalizationService.Get("Str_Tray_Resume")
                : LocalizationService.Get("Str_Tray_Pause");
            _exitItem.Text = LocalizationService.Get("Str_Tray_Exit");
            _notifyIcon.Text = FormatTooltip(_statusLabel);
        }

        private static string FormatTooltip(string statusLabel)
        {
            string tooltip = $"WellPaper — {statusLabel}";
            return tooltip.Length > 63 ? tooltip.Substring(0, 63) : tooltip;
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
