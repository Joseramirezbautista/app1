using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Foundation;
using WinRT.Interop;
using System.IO;
using System;
using System.ComponentModel;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media;

namespace App1
{
    public sealed partial class SettingsPage : Page
    {
        // Se mantienen temporalmente si hay dependencias, pero la lógica de branding ahora es independiente
        private readonly List<IconOpcion> _iconOptions = new();

        // Librería de iconos para servicios
        public List<string> IconosServicioLibreria { get; } = new() {
            "\uE7EC", "\uE945", "\uE7F4", "\uF666", "\uF665", "\uE984", "\uEB41", "\uE7EF", "\uE930", "\uE8B0",
            "\uE7C0", "\uF69E", "\uE7B5", "\uE192", "\uF36E", "\uF552", "\uF259", "\uE8EF", "\uE838", "\uE81C", "\uEC0A", "\uE739",
            "\uE7BF", "\uE819", "\uE719", "\uE734", "\uE74E", "\uE916", "\uE806", "\uE749", "\uE8A1", "\uE818", "\uE193",
            "\uE713", "\uE710", "\uE70F", "\uE8EF", "\uE77B", "\uEA8C", "\uE7B4", "\uE712", "\uE72A", "\uE72B"
        };

        private List<ServicioPrecioVM> _precioItems = new();

        public SettingsPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            // ── Identidad ────────────────────────────────────────────────────
            NombreBox.Text = AppSettings.Instance.NombreApp;

            // ── Servicios ────────────────────────────────────────────────────
            _precioItems = DataStore.Instance.Servicios
                .Select(s => new ServicioPrecioVM(s))
                .ToList();
            PreciosList.ItemsSource = _precioItems;

            FeedbackText.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
        }

        private void ActualizarBotonesQuitar()
        {
            // La visibilidad ahora se gestiona vía x:Bind (AppLogoVis, LoginLogoVis, etc.)
        }

        private void NombreBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            AppSettings.Instance.NombreApp = NombreBox.Text;
        }


        private void SeleccionarIconoApp_Click(object sender, SelectionChangedEventArgs e)
        {
            if (sender is GridView g && g.SelectedItem is string gl)
            {
                AppSettings.Instance.AppBrand.Glyph = gl;
                AppSettings.Instance.AppBrand.UseImage = false;
            }
        }

        private void SeleccionarIconoLogin_Click(object sender, SelectionChangedEventArgs e)
        {
            if (sender is GridView g && g.SelectedItem is string gl)
            {
                AppSettings.Instance.LoginBrand.Glyph = gl;
                AppSettings.Instance.LoginBrand.UseImage = false;
            }
        }

        private void SeleccionarIconoDash_Click(object sender, SelectionChangedEventArgs e)
        {
            if (sender is GridView g && g.SelectedItem is string gl)
            {
                AppSettings.Instance.DashBrand.Glyph = gl;
                AppSettings.Instance.DashBrand.UseImage = false;
            }
        }

        private async void SubirLogoApp_Click(object sender, RoutedEventArgs e) => await SubirImagenModular(AppSettings.Instance.AppBrand, "logo_app");
        private async void SubirLogoLogin_Click(object sender, RoutedEventArgs e) => await SubirImagenModular(AppSettings.Instance.LoginBrand, "logo_login");
        private async void SubirLogoDash_Click(object sender, RoutedEventArgs e) => await SubirImagenModular(AppSettings.Instance.DashBrand, "logo_dash");

        private async Task SubirImagenModular(IdentityBranding brand, string fileNameHint)
        {
            try
            {
                var picker = new FileOpenPicker();
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                if (hwnd == IntPtr.Zero) return;

                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".png");
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");

                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string folderPath = Path.Combine(appData, "App1", "Assets");
                    if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                    string extension = Path.GetExtension(file.Path);
                    string fileName = $"{fileNameHint}_{Guid.NewGuid()}{extension}";
                    string destinationPath = Path.Combine(folderPath, fileName);
                    
                    File.Copy(file.Path, destinationPath, true);

                    brand.ImagePath = destinationPath;
                    brand.UseImage = true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error subiendo imagen modular: {ex.Message}");
            }
        }

        private async void GuardarIdentidad_Click(object sender, RoutedEventArgs e)
        {
            await DataStore.Instance.SaveConfigAsync();
        }

        // ── Servicios: agregar fila nueva ────────────────────────────────────
        private void AgregarServicio_Click(object sender, RoutedEventArgs e)
        {
            _precioItems.Add(new ServicioPrecioVM());
            RefrescarLista();
        }

        // ── Servicios: eliminar fila ─────────────────────────────────────────
        private async void EliminarServicio_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ServicioPrecioVM vm) return;

            if (vm.Servicio != null)
                await DataStore.Instance.EliminarServicioAsync(vm.Servicio);

            _precioItems.Remove(vm);
            RefrescarLista();
        }

        // ── Nueva Gestión Directa de Iconos/Imágenes ──────────────────────────

        private void SeleccionarIconoLibreria_Click(object sender, RoutedEventArgs e)
        {
            // Este se llama desde el GridView dentro del Flyout
            if (sender is GridView grid && grid.SelectedItem is string glyph)
            {
                if (grid.Tag is ServicioPrecioVM vm)
                {
                    vm.IconoGlyph = glyph;
                    vm.EsIconoImagen = false;
                    // Cerrar el flyout (opcional, pero grid no tiene acceso facil al flyout padre aqui)
                }
            }
        }

        private async void SubirImagenDirecta_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is not ServicioPrecioVM vm) return;

            try
            {
                var picker = new FileOpenPicker();
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
                if (hwnd == IntPtr.Zero) return;

                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".png");
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");

                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string folderPath = Path.Combine(appData, "App1", "Assets");
                    if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                    string extension = Path.GetExtension(file.Path);
                    string fileName = $"srv_{Guid.NewGuid()}{extension}";
                    string destinationPath = Path.Combine(folderPath, fileName);

                    File.Copy(file.Path, destinationPath, true);

                    vm.RutaImagen = destinationPath;
                    vm.EsIconoImagen = true;
                }
            }
            catch (Exception) { /* Ignorar errores de interfaz */ }
        }

        // ── Guardar todo ─────────────────────────────────────────────────────
        private async void Guardar_Click(object sender, RoutedEventArgs e)
        {
            // Identidad (ya se actualiza live, pero aseguramos nombre)
            AppSettings.Instance.NombreApp = NombreBox.Text.Trim();

            // Servicios
            int errores = 0;
            var itemsParaProcesar = _precioItems.ToList();

            foreach (var item in itemsParaProcesar)
            {
                string nombreSvc = item.NombreTexto.Trim();
                string unidad    = item.UnidadTexto.Trim();
                string rawPrecio = item.PrecioTexto.Trim().Replace(",", ".");

                // Fila nueva completamente vacía → ignorar silenciosamente
                if (item.Servicio == null
                    && string.IsNullOrEmpty(nombreSvc)
                    && string.IsNullOrEmpty(item.PrecioTexto.Trim()))
                    continue;

                bool precioOk = decimal.TryParse(rawPrecio,
                    NumberStyles.Number, CultureInfo.InvariantCulture,
                    out decimal precio) && precio > 0;

                if (string.IsNullOrEmpty(nombreSvc) || string.IsNullOrEmpty(unidad) || !precioOk)
                {
                    errores++;
                    // Restaurar precio al valor guardado si solo ese campo es inválido
                    if (!precioOk && item.Servicio != null)
                        item.PrecioTexto = item.Servicio.Precio.ToString("0.##");
                    continue;
                }

                if (item.Servicio != null)
                {
                    // Actualizar servicio existente
                    item.Servicio.Nombre = nombreSvc;
                    item.Servicio.Unidad = unidad;
                    item.Servicio.Precio = precio;
                    item.Servicio.Icono  = item.IconoGlyph; // Guardar icono
                    item.Servicio.EsIconoImagen = item.EsIconoImagen;
                    item.Servicio.RutaImagen    = item.RutaImagen;
                    await DataStore.Instance.ActualizarServicioAsync(item.Servicio);
                }
                else
                {
                    // Crear nuevo servicio
                    int newId = DataStore.Instance.Servicios.Count > 0
                        ? DataStore.Instance.Servicios.Max(s => s.Id) + 1 : 1;
 
                    var newSvc = new Servicio
                    {
                        Id     = newId,
                        Nombre = nombreSvc,
                        Icono  = item.IconoGlyph, // Guardar icono
                        EsIconoImagen = item.EsIconoImagen,
                        RutaImagen    = item.RutaImagen,
                        Unidad = unidad,
                        Precio = precio
                    };
                    await DataStore.Instance.AgregarServicioAsync(newSvc);
                    item.Servicio = newSvc;  // ya no es nuevo
                }
            }

            RefrescarLista();

            FeedbackText.Text = errores == 0
                ? "\uE930  Cambios guardados correctamente."
                : $"\uE930  Guardado. {errores} fila(s) con datos invalidos no se actualizaron.";
            FeedbackText.Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(
                errores == 0
                    ? Windows.UI.Color.FromArgb(255, 73, 130, 5)
                    : Windows.UI.Color.FromArgb(255, 202, 80, 16));
            FeedbackText.Visibility = Microsoft.UI.Xaml.Visibility.Visible;

            await Task.Delay(3000);
            FeedbackText.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private void RefrescarLista()
        {
            PreciosList.ItemsSource = null;
            PreciosList.ItemsSource = _precioItems;
        }

        private void ExpIdentidad_Expanding(Expander sender, ExpanderExpandingEventArgs args)
        {
            if (ExpServicios != null) ExpServicios.IsExpanded = false;
        }

        private void ExpServicios_Expanding(Expander sender, ExpanderExpandingEventArgs args)
        {
            if (ExpIdentidad != null) ExpIdentidad.IsExpanded = false;
        }
    }

    // ── Clases auxiliares ────────────────────────────────────────────────────

    public class IconOpcion
    {
        public string Glyph  { get; set; } = "";
        public string Nombre { get; set; } = "";
    }

    public class ServicioPrecioVM : INotifyPropertyChanged
    {
        private string _iconoGlyph = "\uE8EF";
        private bool   _esIconoImagen;
        private string _rutaImagen = "";

        public Servicio? Servicio    { get; set; }
        public string    NombreTexto { get; set; } = string.Empty;
        public string    UnidadTexto { get; set; } = string.Empty;
        public string    PrecioTexto { get; set; } = string.Empty;
 
        public string IconoGlyph 
        { 
            get => _iconoGlyph; 
            set { _iconoGlyph = value; OnPropertyChanged(nameof(IconoGlyph)); }
        }

        public bool EsIconoImagen
        {
            get => _esIconoImagen;
            set { _esIconoImagen = value; OnPropertyChanged(nameof(EsIconoImagen)); OnPropertyChanged(nameof(IconoVisibility)); OnPropertyChanged(nameof(ImagenVisibility)); OnPropertyChanged(nameof(ImagenSource)); }
        }

        public string RutaImagen
        {
            get => _rutaImagen;
            set { _rutaImagen = value; OnPropertyChanged(nameof(RutaImagen)); OnPropertyChanged(nameof(ImagenSource)); }
        }

        public Microsoft.UI.Xaml.Visibility IconoVisibility => EsIconoImagen ? Microsoft.UI.Xaml.Visibility.Collapsed : Microsoft.UI.Xaml.Visibility.Visible;
        public Microsoft.UI.Xaml.Visibility ImagenVisibility => EsIconoImagen ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

        public ImageSource? ImagenSource
        {
            get
            {
                if (!EsIconoImagen || string.IsNullOrEmpty(RutaImagen)) return null;
                try 
                { 
                    string path = RutaImagen;
                    if (!Path.IsPathRooted(path))
                    {
                        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                        path = Path.Combine(appData, "App1", "Assets", path);
                    }
                    return new BitmapImage(new Uri(path)); 
                } 
                catch { return null; }
            }
        }
 
        // Constructor para servicios existentes
        public ServicioPrecioVM(Servicio s)
        {
            Servicio      = s;
            NombreTexto   = s.Nombre ?? string.Empty;
            UnidadTexto   = s.Unidad ?? string.Empty;
            PrecioTexto   = s.Precio.ToString("0.##");
            IconoGlyph    = s.Icono ?? "\uE8EF";
            EsIconoImagen = s.EsIconoImagen;
            RutaImagen    = s.RutaImagen ?? string.Empty;
        }
 
        // Constructor para filas nuevas
        public ServicioPrecioVM()
        {
            Servicio      = null;
            NombreTexto   = "";
            UnidadTexto   = "kg";
            PrecioTexto   = "";
            IconoGlyph    = "\uE8EF";
            EsIconoImagen = false;
            RutaImagen    = "";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class IconGroup : List<string>
    {
        public string Title { get; set; }
        public IconGroup(string title, IEnumerable<string> icons) : base(icons)
        {
            Title = title;
        }
    }
}
