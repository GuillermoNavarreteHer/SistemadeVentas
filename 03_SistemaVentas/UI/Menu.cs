using SistemaVentas.Data;
using SistemaVentas.Models;
using SistemaVentas.Reports;

namespace SistemaVentas.UI
{
    public class Menu
    {
        private readonly VentaRepository    _ventaRepo    = new();
        private readonly ProductoRepository _productoRepo = new();
        private readonly ClienteRepository  _clienteRepo  = new();

        public void MostrarMenuPrincipal()
        {
            bool salir = false;
            while (!salir)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("╔══════════════════════════════════════╗");
                Console.WriteLine("║       SISTEMA DE VENTAS v1.0         ║");
                Console.WriteLine("╚══════════════════════════════════════╝");
                Console.ResetColor();
                Console.WriteLine("\n  1. Nueva venta");
                Console.WriteLine("  2. Ver productos disponibles");
                Console.WriteLine("  3. Cancelar venta");
                Console.WriteLine("  4. Reporte de ventas");
                Console.WriteLine("  5. Clientes");
                Console.WriteLine("  0. Salir");
                Console.Write("\nOpción: ");

                switch (Console.ReadLine())
                {
                    case "1": NuevaVenta();         break;
                    case "2": VerProductos();        break;
                    case "3": CancelarVenta();       break;
                    case "4": ReporteVentas();       break;
                    case "5": MenuClientes();        break;
                    case "0": salir = true;          break;
                }
            }
        }

        // -------------------------------------------------------
        // Nueva Venta (carrito)
        // -------------------------------------------------------
        private void NuevaVenta()
        {
            Console.Clear();
            Console.WriteLine("=== NUEVA VENTA ===\n");

            var venta    = new Venta();
            venta.Folio  = _ventaRepo.GenerarFolio();

            // Seleccionar cliente (opcional)
            Console.Write("ID del cliente (0 = Público General): ");
            venta.ClienteID = int.Parse(Console.ReadLine()!);

            Console.WriteLine("\nAgregar productos (código vacío para terminar):\n");

            while (true)
            {
                Console.Write("Código de producto: ");
                string codigo = Console.ReadLine()!.Trim().ToUpper();

                if (string.IsNullOrEmpty(codigo)) break;

                var producto = _productoRepo.BuscarPorCodigo(codigo);
                if (producto == null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Producto no encontrado.");
                    Console.ResetColor();
                    continue;
                }

                Console.Write($"Cantidad [{producto.Nombre} — Stock: {producto.Stock}]: ");
                if (!int.TryParse(Console.ReadLine(), out int cantidad) || cantidad <= 0)
                {
                    Console.WriteLine("Cantidad inválida."); continue;
                }

                if (cantidad > producto.Stock)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Stock insuficiente. Disponible: {producto.Stock}");
                    Console.ResetColor();
                    continue;
                }

                // Verificar si ya está en carrito
                var existente = venta.Detalles.FirstOrDefault(d => d.ProductoID == producto.ProductoID);
                if (existente != null)
                {
                    existente.Cantidad += cantidad;
                }
                else
                {
                    venta.Detalles.Add(new DetalleVenta
                    {
                        ProductoID      = producto.ProductoID,
                        NombreProducto  = producto.Nombre,
                        Cantidad        = cantidad,
                        PrecioUnitario  = producto.Precio
                    });
                }

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"✓ Agregado: {producto.Nombre} x{cantidad} = ${producto.Precio * cantidad:F2}");
                Console.ResetColor();
            }

            if (!venta.Detalles.Any())
            {
                Console.WriteLine("Venta cancelada — carrito vacío.");
                Pausa(); return;
            }

            venta.CalcularTotales();

            // Mostrar resumen
            Console.WriteLine("\n--- RESUMEN ---");
            foreach (var d in venta.Detalles)
                Console.WriteLine($"  {d.NombreProducto,-30} x{d.Cantidad} = ${d.Subtotal:F2}");

            Console.WriteLine($"\n  Subtotal: ${venta.Subtotal:F2}");
            Console.WriteLine($"  IVA:      ${venta.IVA:F2}");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  TOTAL:    ${venta.Total:F2}");
            Console.ResetColor();

            Console.Write("\n¿Confirmar venta? (s/n): ");
            if (Console.ReadLine()?.ToLower() != "s") { Console.WriteLine("Venta cancelada."); Pausa(); return; }

            venta.FechaVenta = DateTime.Now;
            int id = _ventaRepo.RegistrarVenta(venta);
            venta.VentaID = id;

            Console.Clear();
            TicketGenerator.ImprimirTicket(venta);
            Pausa();
        }

        private void VerProductos()
        {
            Console.Clear();
            Console.WriteLine("=== PRODUCTOS DISPONIBLES ===\n");
            _productoRepo.ObtenerTodos().ForEach(p => Console.WriteLine(p));
            Pausa();
        }

        private void CancelarVenta()
        {
            Console.Clear();
            Console.Write("ID de la venta a cancelar: ");
            int id = int.Parse(Console.ReadLine()!);

            try
            {
                _ventaRepo.CancelarVenta(id);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Venta cancelada y stock restaurado.");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {ex.Message}");
                Console.ResetColor();
            }
            Pausa();
        }

        private void ReporteVentas()
        {
            Console.Clear();
            Console.WriteLine("=== REPORTE DE VENTAS ===\n");
            Console.Write("Fecha inicio (dd/MM/yyyy): ");
            DateTime inicio = DateTime.ParseExact(Console.ReadLine()!, "dd/MM/yyyy", null);
            Console.Write("Fecha fin    (dd/MM/yyyy): ");
            DateTime fin = DateTime.ParseExact(Console.ReadLine()!, "dd/MM/yyyy", null).AddDays(1);

            var ventas = _ventaRepo.ObtenerReporte(inicio, fin);

            Console.WriteLine($"\n{"Folio",-12} {"Cliente",-25} {"Total",10} {"Estado",-10} {"Fecha"}");
            Console.WriteLine(new string('-', 75));

            foreach (var v in ventas)
                Console.WriteLine($"{v.Folio,-12} {v.NombreCliente,-25} ${v.Total,9:F2} {v.Estado,-10} {v.FechaVenta:dd/MM/yyyy HH:mm}");

            Console.WriteLine(new string('-', 75));
            decimal totalActivas = ventas.Where(v => v.Estado == "ACTIVA").Sum(v => v.Total);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\nTotal del período: ${totalActivas:F2} ({ventas.Count(v => v.Estado == "ACTIVA")} ventas)");
            Console.ResetColor();
            Pausa();
        }

        private void MenuClientes()
        {
            Console.Clear();
            Console.WriteLine("=== CLIENTES ===\n");
            Console.WriteLine("  1. Ver clientes");
            Console.WriteLine("  2. Agregar cliente");
            Console.Write("\nOpción: ");

            switch (Console.ReadLine())
            {
                case "1":
                    _clienteRepo.ObtenerTodos().ForEach(c =>
                        Console.WriteLine($"[{c.ClienteID}] {c.Nombre,-25} {c.Telefono}"));
                    break;
                case "2":
                    var c = new Cliente();
                    Console.Write("Nombre:   "); c.Nombre   = Console.ReadLine()!;
                    Console.Write("Correo:   "); c.Correo   = Console.ReadLine()!;
                    Console.Write("Teléfono: "); c.Telefono = Console.ReadLine()!;
                    Console.Write("RFC:      "); c.RFC      = Console.ReadLine()!;
                    int id = _clienteRepo.Insertar(c);
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"Cliente registrado con ID: {id}");
                    Console.ResetColor();
                    break;
            }
            Pausa();
        }

        private static void Pausa()
        {
            Console.Write("\nPresiona ENTER para continuar...");
            Console.ReadLine();
        }
    }
}
