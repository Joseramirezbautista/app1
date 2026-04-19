using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SQLite;
using Windows.Storage;

namespace App1
{
    public class DataStore
    {
        private static DataStore? _instance;
        public static DataStore Instance => _instance ??= new DataStore();

        private SQLiteAsyncConnection _db;
        public SQLiteAsyncConnection Database => _db;
        private bool _isInitialized;

        public ObservableCollection<Servicio> Servicios  { get; } = new();
        public ObservableCollection<Orden>    Ordenes    { get; } = new();
        public ObservableCollection<Producto> Productos  { get; } = new();
        public ObservableCollection<Venta>    Ventas     { get; } = new();

        private DataStore()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folderPath = Path.Combine(appData, "App1");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            string dbPath = Path.Combine(folderPath, "lavantech.db");
            _db = new SQLiteAsyncConnection(dbPath);
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            await _db.CreateTableAsync<Configuracion>();
            await _db.CreateTableAsync<Servicio>();
            await _db.CreateTableAsync<Producto>();
            await _db.CreateTableAsync<Orden>();
            await _db.CreateTableAsync<Venta>();
            await _db.CreateTableAsync<Usuario>();
            await _db.CreateTableAsync<CorteCaja>();

            await LoadConfigIntoSettingsAsync();
            await LoadDataAsync();
            await SeedUsuariosAsync();

            // --- ACTUALIZACIÓN DE ICONOS PARA SERVICIOS EXISTENTES ---
            var defaultIcons = new Dictionary<string, string>
            {
                { "Lavado", "\uE7EC" },
                { "Secado", "\uE945" },
                { "Planchado", "\uE7F4" },
                { "Lav. + Secado", "\uF666" },
                { "Express 24h", "\uE916" },
                { "Tintoreria", "\uE7B5" },
                { "Edredon", "\uF259" },
                { "Zapatos", "\uF36E" }
            };

            foreach (var s in Servicios)
            {
                if (defaultIcons.TryGetValue(s.Nombre, out var nuevoIcono) && s.Icono != nuevoIcono)
                {
                    s.Icono = nuevoIcono;
                    await _db.UpdateAsync(s);
                }
            }

            await SeedDataAsync();

            _isInitialized = true;
        }

        private async Task LoadDataAsync()
        {
            var servicios = await _db.Table<Servicio>().ToListAsync();
            foreach (var s in servicios) Servicios.Add(s);

            var productos = await _db.Table<Producto>().ToListAsync();
            foreach (var p in productos) Productos.Add(p);

            var ordenes = await _db.Table<Orden>().OrderByDescending(x => x.Id).ToListAsync();
            foreach (var o in ordenes) Ordenes.Add(o);

            var ventas = await _db.Table<Venta>().OrderByDescending(x => x.Id).ToListAsync();
            foreach (var v in ventas) Ventas.Add(v);
        }

        private async Task SeedUsuariosAsync()
        {
            var count = await _db.Table<Usuario>().CountAsync();
            if (count == 0)
            {
                var admin = new Usuario
                {
                    Nombre = "admin",
                    Contrasena = HashPassword("1234"),
                    Rol = RolUsuario.Administrador
                };
                await _db.InsertAsync(admin);
            }
        }

        public string HashPassword(string password)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        public async Task<Usuario?> ValidarLoginAsync(string nombre, string password)
        {
            string hashed = HashPassword(password);
            return await _db.Table<Usuario>()
                            .Where(u => u.Nombre.ToLower() == nombre.ToLower() && u.Contrasena == hashed)
                            .FirstOrDefaultAsync();
        }

        public async Task<CorteCaja?> ObtenerCorteActivoAsync()
        {
            return await _db.Table<CorteCaja>().Where(c => c.EstaAbierto).FirstOrDefaultAsync();
        }

        public async Task<int> AbrirCorteAsync(int usuarioId, decimal montoInicial)
        {
            var corte = new CorteCaja
            {
                UsuarioId = usuarioId,
                MontoInicial = montoInicial,
                FechaApertura = DateTime.Now,
                EstaAbierto = true
            };
            return await _db.InsertAsync(corte);
        }

        public async Task<List<CorteCaja>> ObtenerHistorialCortesAsync()
        {
            return await _db.Table<CorteCaja>().OrderByDescending(c => c.FechaApertura).ToListAsync();
        }

        public async Task<decimal> ObtenerIngresosEnRangoAsync(DateTime inicio, DateTime fin)
        {
            // Calculamos ventas reales del periodo (Dinero que entró físicamente)
            // 1. Anticipos de órdenes creadas en este período
            var ordenesNuevas = await _db.Table<Orden>()
                .Where(o => o.FechaEntrada >= inicio && o.FechaEntrada <= fin && o.Estado != EstadoOrden.Cancelado)
                .ToListAsync();
            decimal anticipos = ordenesNuevas.Sum(o => o.Anticipo);

            // 2. Saldos pagados de órdenes (FechaPagoSaldo indica cuándo entró el dinero restante)
            var ordenesPagadas = await _db.Table<Orden>()
                .Where(o => o.FechaPagoSaldo >= inicio && o.FechaPagoSaldo <= fin)
                .ToListAsync();
            decimal saldos = ordenesPagadas.Sum(o => o.Total - o.Anticipo);

            // 3. Ventas directas (Venta de mostrador)
            var ventas = await _db.Table<Venta>()
                .Where(v => v.Fecha >= inicio && v.Fecha <= fin)
                .ToListAsync();
            decimal totalesVentas = ventas.Sum(v => v.Total);

            return anticipos + saldos + totalesVentas;
        }

        public async Task CerrarCorteAsync(int corteId, decimal montoFinal)
        {
            var corte = await _db.GetAsync<CorteCaja>(corteId);
            if (corte == null) return;

            corte.MontoFinalReal = montoFinal;
            corte.FechaCierre = DateTime.Now;
            corte.EstaAbierto = false;

            // Usamos la función centralizada para el cálculo final
            corte.VentasCalculadas = await ObtenerIngresosEnRangoAsync(corte.FechaApertura, corte.FechaCierre.Value);

            await _db.UpdateAsync(corte);
        }

        private async Task SeedDataAsync()
        {
            var servicesCount = await _db.Table<Servicio>().CountAsync();
            if (servicesCount == 0)
            {
                var serviciosSeed = new List<Servicio>
                {
                    new() { Nombre="Lavado",        Icono="\uE7EC", Precio=25,  Unidad="kg"     },
                    new() { Nombre="Secado",         Icono="\uE945", Precio=20,  Unidad="kg"     },
                    new() { Nombre="Planchado",      Icono="\uE7F4", Precio=15,  Unidad="prenda" },
                    new() { Nombre="Lav. + Secado",  Icono="\uF666", Precio=40,  Unidad="kg"     },
                    new() { Nombre="Express 24h",    Icono="\uE916", Precio=55,  Unidad="kg"     },
                    new() { Nombre="Tintoreria",     Icono="\uE7B5", Precio=80,  Unidad="prenda" },
                    new() { Nombre="Edredon",        Icono="\uF259", Precio=120, Unidad="pieza"  },
                    new() { Nombre="Zapatos",        Icono="\uF36E", Precio=60,  Unidad="par"    },
                };
                await _db.InsertAllAsync(serviciosSeed);
                foreach (var s in serviciosSeed) 
                {
                    if (!Servicios.Any(x => x.Id == s.Id)) Servicios.Add(s);
                }
            }

            var productsCount = await _db.Table<Producto>().CountAsync();
            if (productsCount == 0)
            {
                var productosSeed = new List<Producto>
                {
                    new() { Nombre="Detergente en polvo",   CodigoBarra="7501055300856", Existencia=50,  Costo=85.50m  },
                    new() { Nombre="Suavizante de telas",   CodigoBarra="7506306932175", Existencia=30,  Costo=52.00m  },
                    new() { Nombre="Quitamanchas en barra", CodigoBarra="7501019010069", Existencia=8,   Costo=25.00m  },
                    new() { Nombre="Bolsas para ropa",      CodigoBarra="",              Existencia=200, Costo=2.50m   },
                    new() { Nombre="Perchas de plastico",   CodigoBarra="",              Existencia=0,   Costo=8.00m   },
                };
                await _db.InsertAllAsync(productosSeed);
                foreach (var p in productosSeed) 
                {
                    if (!Productos.Any(x => x.Id == p.Id)) Productos.Add(p);
                }
            }

            var ordersCount = await _db.Table<Orden>().CountAsync();
            if (ordersCount == 0 && (await _db.Table<Servicio>().CountAsync()) > 0)
            {
                var rnd      = new Random(42);
                string[] nombres   = { "Maria Lopez", "Juan Garcia", "Ana Perez", "Carlos Ruiz", "Sofia Torres" };
                string[] telefonos = { "555-1234", "555-5678", "555-9012", "555-3456", "555-7890" };
                var estados = new[] { EstadoOrden.Recibido, EstadoOrden.EnProceso, EstadoOrden.Listo, EstadoOrden.Entregado, EstadoOrden.EnProceso };

                var availableServices = await _db.Table<Servicio>().ToListAsync();

                for (int i = 0; i < 5; i++)
                {
                    var svc = availableServices[rnd.Next(availableServices.Count)];
                    var o = new Orden
                    {
                        NombreCliente = nombres[i],
                        Telefono      = telefonos[i],
                        FechaEntrada  = DateTime.Now.AddHours(-(i * 3 + 1)),
                        Items         = new List<OrdenItem> { new() { Servicio = svc, Cantidad = rnd.Next(1, 5) } },
                        Notas         = "",
                        Estado        = estados[i]
                    };
                    await _db.InsertAsync(o);
                    Ordenes.Add(o);
                }
            }
        }

        public async Task<Orden> CrearOrdenAsync(string cliente, string telefono, string direccion, bool esDomicilio, List<OrdenItem> items, string notas, decimal anticipo, DateTime fechaEntrega)
        {
            var orden = new Orden
            {
                NombreCliente          = cliente,
                Telefono               = telefono,
                Direccion              = direccion,
                EsEntregaADomicilio    = esDomicilio,
                FechaEntrada           = DateTime.Now,
                FechaEntregaProgramada = fechaEntrega,
                Items                  = new List<OrdenItem>(items),
                Notas                  = notas,
                Anticipo               = anticipo,
                Estado                 = EstadoOrden.Recibido
            };
            await _db.InsertAsync(orden);
            Ordenes.Insert(0, orden);
            return orden;
        }

        public async Task<Producto> AgregarProductoAsync(string nombre, string codigo, decimal existencia, decimal costo)
        {
            var p = new Producto
            {
                Nombre      = nombre,
                CodigoBarra = codigo,
                Existencia  = existencia,
                Costo       = costo
            };
            await _db.InsertAsync(p);
            Productos.Add(p);
            return p;
        }

        public async Task ActualizarOrdenAsync(Orden orden)
        {
            // Si el estado cambia a Entregado, marcamos la fecha de pago del saldo
            if (orden.Estado == EstadoOrden.Entregado && orden.FechaPagoSaldo == null)
            {
                orden.FechaPagoSaldo = DateTime.Now;
            }
            else if (orden.Estado != EstadoOrden.Entregado)
            {
                orden.FechaPagoSaldo = null;
            }

            await _db.UpdateAsync(orden);
        }

        public async Task ActualizarProductoAsync(Producto producto)
        {
            await _db.UpdateAsync(producto);
        }

        public async Task<Venta> CrearVentaAsync(List<VentaItem> items, decimal total, decimal recibido)
        {
            var venta = new Venta
            {
                Fecha    = DateTime.Now,
                Items    = new List<VentaItem>(items),
                Total    = total,
                Recibido = recibido
            };
            await _db.InsertAsync(venta);
            Ventas.Insert(0, venta);
            return venta;
        }

        public async Task AgregarServicioAsync(Servicio servicio)
        {
            await _db.InsertAsync(servicio);
            Servicios.Add(servicio);
        }

        public async Task ActualizarServicioAsync(Servicio servicio)
        {
            await _db.UpdateAsync(servicio);
        }

        public async Task EliminarServicioAsync(Servicio servicio)
        {
            await _db.DeleteAsync(servicio);
            Servicios.Remove(servicio);
        }

        // --- GESTIÓN DE CONFIGURACIÓN ---
        private async Task LoadConfigIntoSettingsAsync()
        {
            try
            {
                var config = await _db.Table<Configuracion>().FirstOrDefaultAsync();
                if (config != null)
                {
                    AppSettings.Instance.LoadFromConfig(config);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando config: {ex.Message}");
                // Intento fallback básico
                try {
                    var result = await _db.QueryAsync<Configuracion>("SELECT * FROM Configuracion LIMIT 1");
                    if (result.Any()) {
                        var c = result[0];
                        AppSettings.Instance.LoadFromConfig(result[0]);
                    }
                } catch { }
            }
        }

        public async Task SaveConfigAsync()
        {
            var config = await _db.Table<Configuracion>().FirstOrDefaultAsync();
            if (config == null) config = new Configuracion();

            var s = AppSettings.Instance;
            config.NombreNegocio = s.NombreApp;

            // App / Shell
            config.AppGlyph = s.AppBrand.Glyph;
            config.AppImgPath = s.AppBrand.ImagePath;
            config.AppUseImg = s.AppBrand.UseImage;

            // Login
            config.LoginGlyph = s.LoginBrand.Glyph;
            config.LoginImgPath = s.LoginBrand.ImagePath;
            config.LoginUseImg = s.LoginBrand.UseImage;

            // Dashboard
            config.DashGlyph = s.DashBrand.Glyph;
            config.DashImgPath = s.DashBrand.ImagePath;
            config.DashUseImg = s.DashBrand.UseImage;

            // Mensajes WhatsApp
            config.MsgNuevaOrden = s.MsgNuevaOrden;
            config.MsgOrdenLista = s.MsgOrdenLista;

            // Tickets Impresos
            config.TicketHeader = s.TicketHeader;
            config.TicketSubHeader = s.TicketSubHeader;
            config.TicketFooter = s.TicketFooter;

            if (config.Id == 0) await _db.InsertAsync(config);
            else await _db.UpdateAsync(config);
        }

        // --- ACTUALIZACIÓN MASIVA DE CLIENTE ---
        public async Task ActualizarInformacionClienteAsync(string nombreOriginal, string nuevoNombre, string nuevoTel, string nuevaDir)
        {
            // 1. Obtener todas las órdenes que coincidan con el nombre original
            var aActualizar = await _db.Table<Orden>()
                .Where(o => o.NombreCliente == nombreOriginal)
                .ToListAsync();

            if (aActualizar.Any())
            {
                foreach (var o in aActualizar)
                {
                    o.NombreCliente = nuevoNombre;
                    o.Telefono      = nuevoTel;
                    o.Direccion     = nuevaDir;
                    await _db.UpdateAsync(o);
                }

                // 2. Sincronizar la colección en memoria
                foreach (var oMemoria in Ordenes.Where(x => x.NombreCliente == nombreOriginal))
                {
                    oMemoria.NombreCliente = nuevoNombre;
                    oMemoria.Telefono      = nuevoTel;
                    oMemoria.Direccion     = nuevaDir;
                }
            }
        }
    }
}

