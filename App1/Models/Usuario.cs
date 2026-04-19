using SQLite;

namespace App1
{
    public enum RolUsuario { Administrador, Empleado }

    public class Usuario
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Contrasena { get; set; } = ""; // SHA256 Hash
        public RolUsuario Rol { get; set; } = RolUsuario.Empleado;
    }
}
