using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace WellPaper.Models
{
    public sealed class WorkshopItem : INotifyPropertyChanged
    {
        private string _id = string.Empty;
        private string _name = string.Empty;
        private string _author = "wellyeah";
        private string _description = string.Empty;
        private string _category = "Минимализм";
        private List<string> _tags = new List<string>();
        private string _fileSizeText = "—";
        private string _downloadUrl = string.Empty;
        private string _previewUrl = string.Empty;
        private string _fileExtension = ".html";
        private WallpaperKind _kind = WallpaperKind.Html;
        private ImageSource? _thumbnail;
        private bool _isDownloading;
        private double _downloadProgress;
        private bool _isInstalled;

        public string Id
        {
            get => _id;
            set => SetField(ref _id, value);
        }

        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        public string Author
        {
            get => _author;
            set => SetField(ref _author, value);
        }

        public string Description
        {
            get => _description;
            set => SetField(ref _description, value);
        }

        public string Category
        {
            get => _category;
            set => SetField(ref _category, value);
        }

        public List<string> Tags
        {
            get => _tags;
            set
            {
                if (SetField(ref _tags, value ?? new List<string>()))
                {
                    OnPropertyChanged(nameof(TagsDisplay));
                }
            }
        }

        public string FileSizeText
        {
            get => _fileSizeText;
            set => SetField(ref _fileSizeText, value);
        }

        public string DownloadUrl
        {
            get => _downloadUrl;
            set => SetField(ref _downloadUrl, value);
        }

        public string PreviewUrl
        {
            get => _previewUrl;
            set => SetField(ref _previewUrl, value);
        }

        public string FileExtension
        {
            get => _fileExtension;
            set => SetField(ref _fileExtension, value);
        }

        public WallpaperKind Kind
        {
            get => _kind;
            set => SetField(ref _kind, value);
        }

        [JsonIgnore]
        public ImageSource? Thumbnail
        {
            get => _thumbnail;
            set
            {
                if (SetField(ref _thumbnail, value))
                {
                    OnPropertyChanged(nameof(HasThumbnail));
                }
            }
        }

        [JsonIgnore]
        public bool HasThumbnail => _thumbnail != null;

        [JsonIgnore]
        public bool IsDownloading
        {
            get => _isDownloading;
            set
            {
                if (SetField(ref _isDownloading, value))
                {
                    OnPropertyChanged(nameof(ButtonLabel));
                    OnPropertyChanged(nameof(CanDownload));
                }
            }
        }

        [JsonIgnore]
        public double DownloadProgress
        {
            get => _downloadProgress;
            set
            {
                if (SetField(ref _downloadProgress, value))
                {
                    OnPropertyChanged(nameof(ButtonLabel));
                    OnPropertyChanged(nameof(ProgressRatio));
                }
            }
        }

        [JsonIgnore]
        public double ProgressRatio => Math.Clamp(_downloadProgress / 100.0, 0.0, 1.0);

        [JsonIgnore]
        public bool IsInstalled
        {
            get => _isInstalled;
            set
            {
                if (SetField(ref _isInstalled, value))
                {
                    OnPropertyChanged(nameof(ButtonLabel));
                    OnPropertyChanged(nameof(CanDownload));
                }
            }
        }

        [JsonIgnore]
        public bool CanDownload => !IsDownloading;

        [JsonIgnore]
        public string ButtonLabel => IsDownloading
            ? Services.LocalizationService.Format("Str_Ws_DownloadingFmt", (int)Math.Round(DownloadProgress))
            : IsInstalled
                ? Services.LocalizationService.Get("Str_Ws_Installed")
                : Services.LocalizationService.Get("Str_Ws_Download");

        public void RefreshLocalizedProperties()
        {
            OnPropertyChanged(nameof(ButtonLabel));
        }

        [JsonIgnore]
        public string TagsDisplay => Tags.Count == 0
            ? $"#{Category}"
            : string.Join("  ", Tags.Select(t => t.StartsWith('#') ? t : $"#{t}"));

        public event PropertyChangedEventHandler? PropertyChanged;

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
