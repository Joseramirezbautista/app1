using System;
using System.ComponentModel;
using SQLite;

namespace App1
{
    public class Servicio : INotifyPropertyChanged
    {
        private string  _nombre = "";
        private string  _unidad = "";
        private decimal _precio;

        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Nombre
        {
            get => _nombre;
            set { _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        public string Icono { get; set; } = "";
        public bool   EsIconoImagen { get; set; }
        public string RutaImagen    { get; set; } = "";

        public string Unidad
        {
            get => _unidad;
            set { _unidad = value; OnPropertyChanged(nameof(Unidad)); OnPropertyChanged(nameof(PrecioDisplay)); }
        }

        public decimal Precio
        {
            get => _precio;
            set { _precio = value; OnPropertyChanged(nameof(Precio)); OnPropertyChanged(nameof(PrecioDisplay)); }
        }

        public string PrecioDisplay => $"${Precio:N0} / {Unidad}";

        [Ignore]
        public Microsoft.UI.Xaml.Visibility IconoVisibility => EsIconoImagen ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;

        [Ignore]
        public Microsoft.UI.Xaml.Visibility ImagenVisibility => EsIconoImagen ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

        [Ignore]
        public Microsoft.UI.Xaml.Media.ImageSource? ImagenSource
        {
            get
            {
                if (!EsIconoImagen || string.IsNullOrEmpty(RutaImagen)) return null;
                try 
                { 
                    string path = RutaImagen;
                    if (!System.IO.Path.IsPathRooted(path))
                    {
                        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        path = System.IO.Path.Combine(appData, "App1", "Assets", path);
                    }
                    return new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(path)); 
                } 
                catch { return null; }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

