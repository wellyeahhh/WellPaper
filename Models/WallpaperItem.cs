using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace WellPaper.Models
{
    public enum WallpaperKind
    {
        BuiltInHtml,
        Video,
        Html,
        Photo
    }

    public sealed class WallpaperItem : INotifyPropertyChanged
    {
        private string _id = string.Empty;
        private string _name = string.Empty;
        private string _filePath = string.Empty;
        private string? _thumbnailPath;
        private string? _description;
        private WallpaperKind _kind;
        private bool _isBuiltIn;
        private bool _isInteractive;
        private bool _isSelected;
        private bool _isFavorite;
        private ImageSource? _thumbnail;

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

        public string FilePath
        {
            get => _filePath;
            set
            {
                if (SetField(ref _filePath, value))
                {
                    OnPropertyChanged(nameof(Subtitle));
                }
            }
        }

        public string? ThumbnailPath
        {
            get => _thumbnailPath;
            set => SetField(ref _thumbnailPath, value);
        }

        [JsonIgnore]
        public string? Description
        {
            get => _description;
            set
            {
                if (SetField(ref _description, value))
                {
                    OnPropertyChanged(nameof(Subtitle));
                }
            }
        }

        public WallpaperKind Kind
        {
            get => _kind;
            set
            {
                if (SetField(ref _kind, value))
                {
                    OnPropertyChanged(nameof(TypeBadge));
                    OnPropertyChanged(nameof(Subtitle));
                    OnPropertyChanged(nameof(IsBuiltInPreview));
                }
            }
        }

        public bool IsBuiltIn
        {
            get => _isBuiltIn;
            set => SetField(ref _isBuiltIn, value);
        }

        [JsonIgnore]
        public bool IsInteractive
        {
            get => _isInteractive;
            set
            {
                if (SetField(ref _isInteractive, value))
                {
                    OnPropertyChanged(nameof(TypeBadge));
                }
            }
        }

        [JsonIgnore]
        public bool IsSelected
        {
            get => _isSelected;
            set => SetField(ref _isSelected, value);
        }

        [JsonIgnore]
        public bool IsFavorite
        {
            get => _isFavorite;
            set => SetField(ref _isFavorite, value);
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
        public bool IsBuiltInPreview => Kind == WallpaperKind.BuiltInHtml;

        [JsonIgnore]
        public string TypeBadge => IsInteractive
            ? Services.LocalizationService.Get("Str_Badge_Interactive")
            : Kind switch
            {
                WallpaperKind.BuiltInHtml => Services.LocalizationService.Get("Str_Badge_BuiltIn"),
                WallpaperKind.Video => Services.LocalizationService.Get("Str_Badge_Video"),
                WallpaperKind.Html => Services.LocalizationService.Get("Str_Badge_Html"),
                WallpaperKind.Photo => Services.LocalizationService.Get("Str_Badge_Photo"),
                _ => Services.LocalizationService.Get("Str_Badge_Default")
            };

        [JsonIgnore]
        public string Subtitle => Kind switch
        {
            WallpaperKind.BuiltInHtml when !string.IsNullOrWhiteSpace(Description) => Description,
            WallpaperKind.BuiltInHtml => Services.LocalizationService.Get("Str_Sub_BuiltInAnim"),
            _ when !string.IsNullOrWhiteSpace(FilePath) => Path.GetFileName(FilePath),
            _ => Services.LocalizationService.Get("Str_Sub_LocalFile")
        };

        public void RefreshLocalizedProperties()
        {
            OnPropertyChanged(nameof(TypeBadge));
            OnPropertyChanged(nameof(Subtitle));
        }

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
