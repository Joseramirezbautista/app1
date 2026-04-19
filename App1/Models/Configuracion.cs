using SQLite;

namespace App1
{
    public class Configuracion
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string NombreNegocio { get; set; } = "LavanTech";
        
        // App / Shell
        public string AppGlyph { get; set; } = "\uF0E3";
        public string AppImgPath { get; set; } = string.Empty;
        public bool AppUseImg { get; set; } = false;

        // Login
        public string LoginGlyph { get; set; } = "\uF0E3";
        public string LoginImgPath { get; set; } = string.Empty;
        public bool LoginUseImg { get; set; } = false;

        // Dashboard
        public string DashGlyph { get; set; } = "\uF0E3";
        public string DashImgPath { get; set; } = string.Empty;
        public bool DashUseImg { get; set; } = false;

        // Mensajes WhatsApp
        public string MsgNuevaOrden { get; set; } = string.Empty;
        public string MsgOrdenLista { get; set; } = string.Empty;

        // Tickets Impresos
        public string TicketHeader { get; set; } = string.Empty;
        public string TicketSubHeader { get; set; } = string.Empty;
        public string TicketFooter { get; set; } = string.Empty;
    }
}
