using System.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;

namespace App1
{
    public class IdentityBranding : INotifyPropertyChanged
    {
        private string _glyph = "\uF0E3";
        private string _imagePath = string.Empty;
        private bool _useImage = false;

        public string Glyph
        {
            get => _glyph;
            set { if (_glyph == value) return; _glyph = value; OnPropertyChanged(nameof(Glyph)); }
        }

        public string ImagePath
        {
            get => _imagePath;
            set { if (_imagePath == value) return; _imagePath = value; OnPropertyChanged(nameof(ImagePath)); OnPropertyChanged(nameof(ImageSource)); }
        }

        public bool UseImage
        {
            get => _useImage;
            set { if (_useImage == value) return; _useImage = value; OnPropertyChanged(nameof(UseImage)); OnPropertyChanged(nameof(IconVisibility)); OnPropertyChanged(nameof(ImageVisibility)); }
        }

        public Microsoft.UI.Xaml.Visibility IconVisibility => UseImage ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        public Microsoft.UI.Xaml.Visibility ImageVisibility => UseImage ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

        public ImageSource? ImageSource
        {
            get
            {
                if (!UseImage || string.IsNullOrEmpty(ImagePath)) return null;
                try
                {
                    string uriPath = ImagePath.StartsWith("ms-appdata") ? ImagePath : "ms-appdata:///local/" + System.IO.Path.GetFileName(ImagePath);
                    return new BitmapImage(new Uri(uriPath));
                }
                catch { return null; }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
