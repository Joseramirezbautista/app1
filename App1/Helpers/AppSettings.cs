using System.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;

namespace App1
{
    public class AppSettings : INotifyPropertyChanged
    {
        private static AppSettings? _instance;
        public static AppSettings Instance => _instance ??= new AppSettings();

        private string _nombreApp = "LavanTech";
        private string _msgNuevaOrden = string.Empty;
        private string _msgOrdenLista = string.Empty;
        private string _ticketHeader = string.Empty;
        private string _ticketSubHeader = string.Empty;
        private string _ticketFooter = string.Empty;
        
        // Módulos independientes de identidad
        public IdentityBranding AppBrand { get; } = new IdentityBranding();
        public IdentityBranding LoginBrand { get; } = new IdentityBranding();
        public IdentityBranding DashBrand { get; } = new IdentityBranding();

        private bool _isInternalChange;

        public string NombreApp
        {
            get => _nombreApp;
            set 
            { 
                if (_nombreApp == value) return;
                _nombreApp = value; 
                OnPropertyChanged(nameof(NombreApp)); 
                SaveToDb();
            }
        }

        public string MsgNuevaOrden
        {
            get => _msgNuevaOrden;
            set
            {
                if (_msgNuevaOrden == value) return;
                _msgNuevaOrden = value;
                OnPropertyChanged(nameof(MsgNuevaOrden));
                SaveToDb();
            }
        }

        public string MsgOrdenLista
        {
            get => _msgOrdenLista;
            set
            {
                if (_msgOrdenLista == value) return;
                _msgOrdenLista = value;
                OnPropertyChanged(nameof(MsgOrdenLista));
                SaveToDb();
            }
        }

        public string TicketHeader
        {
            get => _ticketHeader;
            set
            {
                if (_ticketHeader == value) return;
                _ticketHeader = value;
                OnPropertyChanged(nameof(TicketHeader));
                SaveToDb();
            }
        }

        public string TicketSubHeader
        {
            get => _ticketSubHeader;
            set
            {
                if (_ticketSubHeader == value) return;
                _ticketSubHeader = value;
                OnPropertyChanged(nameof(TicketSubHeader));
                SaveToDb();
            }
        }

        public string TicketFooter
        {
            get => _ticketFooter;
            set
            {
                if (_ticketFooter == value) return;
                _ticketFooter = value;
                OnPropertyChanged(nameof(TicketFooter));
                SaveToDb();
            }
        }

        public void LoadFromConfig(Configuracion c)
        {
            _isInternalChange = true;
            NombreApp = c.NombreNegocio ?? "LavanTech";

            // Mensajes (Si están vacíos, cargamos los predeterminados para que el usuario los vea y edite)
            MsgNuevaOrden = !string.IsNullOrWhiteSpace(c.MsgNuevaOrden) ? c.MsgNuevaOrden : 
                "*{{NEGOCIO}} - Recibo Digital* 🧺\n" +
                "--------------------------\n" +
                "*Folio:* {{FOLIO}}\n" +
                "*Cliente:* {{CLIENTE}}\n" +
                "--------------------------\n" +
                "*Detalle de Servicios:*\n" +
                "{{DETALLE}}\n" +
                "--------------------------\n" +
                "*Total:* {{TOTAL}}\n" +
                "*Abono:* {{ABONO}}\n" +
                "*Saldo Pendiente: {{SALDO}}* ⚠️\n" +
                "--------------------------\n" +
                "📅 *Entrega aprox:* {{ENTREGA}}\n" +
                "--------------------------\n" +
                "¡Muchas gracias por su preferencia! ✨";

            MsgOrdenLista = !string.IsNullOrWhiteSpace(c.MsgOrdenLista) ? c.MsgOrdenLista :
                "*{{NEGOCIO}}* 🧺\n" +
                "¡Hola {{CLIENTE}}!\n" +
                "Te informamos que tu orden *{{FOLIO}}* ya está lista para su recolección.\n" +
                "*Saldo Pendiente: {{SALDO}}*\n" +
                "Te esperamos. ✨";

            // Tickets Impresos (Valores por defecto si están vacíos)
            TicketHeader = !string.IsNullOrWhiteSpace(c.TicketHeader) ? c.TicketHeader : "LAVANTECH";
            TicketSubHeader = !string.IsNullOrWhiteSpace(c.TicketSubHeader) ? c.TicketSubHeader : "Servicio de Lavandería\nTel: (55) 1234-5678";
            TicketFooter = !string.IsNullOrWhiteSpace(c.TicketFooter) ? c.TicketFooter : "¡Gracias por su preferencia!\nConserve su ticket para recoger sus prendas.";

            // Cargar App / Shell
            AppBrand.Glyph = c.AppGlyph ?? "\uF0E3";
            AppBrand.ImagePath = c.AppImgPath ?? string.Empty;
            AppBrand.UseImage = c.AppUseImg;

            // Cargar Login
            LoginBrand.Glyph = c.LoginGlyph ?? "\uF0E3";
            LoginBrand.ImagePath = c.LoginImgPath ?? string.Empty;
            LoginBrand.UseImage = c.LoginUseImg;

            // Cargar Dashboard
            DashBrand.Glyph = c.DashGlyph ?? "\uF0E3";
            DashBrand.ImagePath = c.DashImgPath ?? string.Empty;
            DashBrand.UseImage = c.DashUseImg;

            _isInternalChange = false;
        }

        private async void SaveToDb()
        {
            if (_isInternalChange) return;
            await DataStore.Instance.SaveConfigAsync();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
