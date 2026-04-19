using Microsoft.UI;
using Windows.UI;
using System;

namespace App1
{
    public class SesionLogica
    {
        public event EventHandler? TurnoEstadoCambiado;

        public void NotificarCambioTurno()
        {
            TurnoEstadoCambiado?.Invoke(this, EventArgs.Empty);
        }

        private static SesionLogica? _instance;
        public static SesionLogica Instance => _instance ??= new SesionLogica();

        public Usuario? UsuarioActual { get; set; }
        public CorteCaja? CorteActual { get; set; }

        public bool EsAdmin => UsuarioActual?.Rol == RolUsuario.Administrador;
        public bool HayCorteAbierto => CorteActual != null;
        public bool CorteActivo() => CorteActual != null;

        public void Logout()
        {
            UsuarioActual = null;
            CorteActual = null;
        }
    }
}
