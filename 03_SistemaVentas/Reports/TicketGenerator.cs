using SistemaVentas.Models;

namespace SistemaVentas.Reports
{
    public static class TicketGenerator
    {
        private const int ANCHO = 44;

        public static void ImprimirTicket(Venta venta)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Linea('=');
            CentrarTexto("MI TIENDA S.A. DE C.V.");
            CentrarTexto("RFC: MITI900101ABC");
            CentrarTexto("Av. Insurgentes 100, CDMX");
            CentrarTexto("Tel: 55 1234 5678");
            Linea('-');
            Console.WriteLine($" Folio:    {venta.Folio}");
            Console.WriteLine($" Fecha:    {venta.FechaVenta:dd/MM/yyyy HH:mm}");
            Console.WriteLine($" Cliente:  {(string.IsNullOrEmpty(venta.NombreCliente) ? "Público General" : venta.NombreCliente)}");
            Linea('-');
            Console.WriteLine($" {"Producto",-22} {"Cant",4} {"P.U.",8} {"Sub",8}");
            Linea('-');

            foreach (var d in venta.Detalles)
            {
                string nombre = d.NombreProducto.Length > 22
                    ? d.NombreProducto[..22]
                    : d.NombreProducto.PadRight(22);

                Console.WriteLine($" {nombre} {d.Cantidad,4} {d.PrecioUnitario,8:F2} {d.Subtotal,8:F2}");
            }

            Linea('-');
            Console.WriteLine($" {"Subtotal:",32} {venta.Subtotal,8:F2}");
            Console.WriteLine($" {"IVA (16%):",32} {venta.IVA,8:F2}");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($" {"TOTAL:",32} {venta.Total,8:F2}");
            Console.ForegroundColor = ConsoleColor.White;
            Linea('=');
            CentrarTexto("¡Gracias por su compra!");
            CentrarTexto("Conserve su ticket");
            Linea('=');
            Console.ResetColor();
        }

        private static void Linea(char c) => Console.WriteLine(new string(c, ANCHO));

        private static void CentrarTexto(string texto)
        {
            int padding = (ANCHO - texto.Length) / 2;
            Console.WriteLine(texto.PadLeft(padding + texto.Length));
        }
    }
}
