namespace SistemaVentas.Models
{
    public class Cliente
    {
        public int ClienteID    { get; set; }
        public string Nombre    { get; set; } = string.Empty;
        public string Correo    { get; set; } = string.Empty;
        public string Telefono  { get; set; } = string.Empty;
        public string RFC       { get; set; } = string.Empty;
    }

    public class Producto
    {
        public int ProductoID   { get; set; }
        public string Codigo    { get; set; } = string.Empty;
        public string Nombre    { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public decimal Precio   { get; set; }
        public int Stock        { get; set; }

        public override string ToString() =>
            $"[{Codigo}] {Nombre,-30} | ${Precio,8:F2} | Stock: {Stock}";
    }

    public class DetalleVenta
    {
        public int ProductoID       { get; set; }
        public string NombreProducto{ get; set; } = string.Empty;
        public int Cantidad         { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal     => Cantidad * PrecioUnitario;
    }

    public class Venta
    {
        public int VentaID          { get; set; }
        public string Folio         { get; set; } = string.Empty;
        public int ClienteID        { get; set; }
        public string NombreCliente { get; set; } = string.Empty;
        public List<DetalleVenta> Detalles { get; set; } = new();
        public decimal Subtotal     { get; set; }
        public decimal IVA          { get; set; }
        public decimal Total        { get; set; }
        public string Estado        { get; set; } = "ACTIVA";
        public DateTime FechaVenta  { get; set; }

        public void CalcularTotales()
        {
            Subtotal = Detalles.Sum(d => d.Subtotal);
            IVA      = Math.Round(Subtotal * 0.16m, 2);
            Total    = Subtotal + IVA;
        }
    }
}
