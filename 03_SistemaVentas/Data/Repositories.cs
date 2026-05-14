using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using SistemaVentas.Models;

namespace SistemaVentas.Data
{
    public class VentaRepository
    {
        private readonly string _conn;
        public VentaRepository() => _conn = DatabaseConfig.ConnectionString;

        // -------------------------------------------------------
        // Registrar venta completa
        // -------------------------------------------------------
        public int RegistrarVenta(Venta venta)
        {
            // Serializar detalles a JSON para el procedimiento
            var detallesJson = JsonSerializer.Serialize(
                venta.Detalles.Select(d => new
                {
                    d.ProductoID,
                    d.Cantidad,
                    d.PrecioUnitario
                })
            );

            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand("sp_RegistrarVenta", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@ClienteID", venta.ClienteID);
            cmd.Parameters.AddWithValue("@Folio",     venta.Folio);
            cmd.Parameters.AddWithValue("@Subtotal",  venta.Subtotal);
            cmd.Parameters.AddWithValue("@IVA",       venta.IVA);
            cmd.Parameters.AddWithValue("@Total",     venta.Total);
            cmd.Parameters.AddWithValue("@Detalles",  detallesJson);

            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        // -------------------------------------------------------
        // Cancelar venta
        // -------------------------------------------------------
        public void CancelarVenta(int ventaID)
        {
            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand("sp_CancelarVenta", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@VentaID", ventaID);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        // -------------------------------------------------------
        // Reporte por período
        // -------------------------------------------------------
        public List<Venta> ObtenerReporte(DateTime inicio, DateTime fin)
        {
            var lista = new List<Venta>();

            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand("sp_ReporteVentas", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@FechaInicio", inicio);
            cmd.Parameters.AddWithValue("@FechaFin",    fin);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                lista.Add(new Venta
                {
                    Folio         = reader.GetString(reader.GetOrdinal("Folio")),
                    NombreCliente = reader.GetString(reader.GetOrdinal("Cliente")),
                    Subtotal      = reader.GetDecimal(reader.GetOrdinal("Subtotal")),
                    IVA           = reader.GetDecimal(reader.GetOrdinal("IVA")),
                    Total         = reader.GetDecimal(reader.GetOrdinal("Total")),
                    Estado        = reader.GetString(reader.GetOrdinal("Estado")),
                    FechaVenta    = reader.GetDateTime(reader.GetOrdinal("FechaVenta"))
                });
            }

            return lista;
        }

        // -------------------------------------------------------
        // Generar folio único
        // -------------------------------------------------------
        public string GenerarFolio()
        {
            string prefix = DateTime.Now.ToString("yyMMdd");

            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand(
                "SELECT COUNT(*) FROM Ventas WHERE Folio LIKE @prefix + '%'", conn);
            cmd.Parameters.AddWithValue("@prefix", prefix);

            conn.Open();
            int count = (int)cmd.ExecuteScalar();
            return $"{prefix}-{(count + 1):D3}";
        }
    }

    // -------------------------------------------------------
    // Repositorio de productos (versión ventas)
    // -------------------------------------------------------
    public class ProductoRepository
    {
        private readonly string _conn;
        public ProductoRepository() => _conn = DatabaseConfig.ConnectionString;

        public List<Producto> ObtenerTodos()
        {
            var lista = new List<Producto>();
            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand(
                @"SELECT p.ProductoID, p.Codigo, p.Nombre, 
                         c.Nombre AS Categoria, p.Precio, p.Stock
                  FROM Productos p
                  INNER JOIN Categorias c ON p.CategoriaID = c.CategoriaID
                  WHERE p.Activo = 1 AND p.Stock > 0
                  ORDER BY p.Nombre", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Producto
                {
                    ProductoID = reader.GetInt32(0),
                    Codigo     = reader.GetString(1),
                    Nombre     = reader.GetString(2),
                    Categoria  = reader.GetString(3),
                    Precio     = reader.GetDecimal(4),
                    Stock      = reader.GetInt32(5)
                });
            }
            return lista;
        }

        public Producto? BuscarPorCodigo(string codigo)
        {
            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand(
                @"SELECT p.ProductoID, p.Codigo, p.Nombre, 
                         c.Nombre AS Categoria, p.Precio, p.Stock
                  FROM Productos p
                  INNER JOIN Categorias c ON p.CategoriaID = c.CategoriaID
                  WHERE p.Codigo = @codigo AND p.Activo = 1", conn);
            cmd.Parameters.AddWithValue("@codigo", codigo);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return new Producto
            {
                ProductoID = reader.GetInt32(0),
                Codigo     = reader.GetString(1),
                Nombre     = reader.GetString(2),
                Categoria  = reader.GetString(3),
                Precio     = reader.GetDecimal(4),
                Stock      = reader.GetInt32(5)
            };
        }
    }

    // -------------------------------------------------------
    // Repositorio de clientes
    // -------------------------------------------------------
    public class ClienteRepository
    {
        private readonly string _conn;
        public ClienteRepository() => _conn = DatabaseConfig.ConnectionString;

        public List<Cliente> ObtenerTodos()
        {
            var lista = new List<Cliente>();
            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand(
                "SELECT ClienteID, Nombre, Correo, Telefono FROM Clientes ORDER BY Nombre", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Cliente
                {
                    ClienteID = reader.GetInt32(0),
                    Nombre    = reader.GetString(1),
                    Correo    = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Telefono  = reader.IsDBNull(3) ? "" : reader.GetString(3)
                });
            }
            return lista;
        }

        public int Insertar(Cliente c)
        {
            using var conn = new SqlConnection(_conn);
            using var cmd  = new SqlCommand(
                "INSERT INTO Clientes (Nombre, Correo, Telefono, RFC) VALUES (@n,@e,@t,@r); SELECT SCOPE_IDENTITY();", conn);
            cmd.Parameters.AddWithValue("@n", c.Nombre);
            cmd.Parameters.AddWithValue("@e", c.Correo);
            cmd.Parameters.AddWithValue("@t", c.Telefono);
            cmd.Parameters.AddWithValue("@r", c.RFC);

            conn.Open();
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }
}
