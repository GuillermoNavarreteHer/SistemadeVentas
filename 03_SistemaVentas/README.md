# 🛒 Sistema de Ventas - C# + SQL Server

Proyecto final de la materia **Ingeniería de Software I**.  
Sistema de punto de venta con carrito de compra, generación de tickets y reportes por período.

## 🎯 Funcionalidades

- Gestión de clientes y productos
- Registro de ventas con múltiples artículos (carrito)
- Cálculo automático de totales e IVA (16%)
- Historial de ventas por cliente o por fecha
- Reporte de ventas diarias / mensuales
- Cancelación de venta con restauración de stock
- Generación de ticket de venta en consola

## 🛠️ Tecnologías

- C# (.NET 6)
- SQL Server
- ADO.NET con transacciones
- Patrón Repository

## 🗃️ Base de Datos

Ejecuta `database/ventas_db.sql` en SQL Server antes de correr la aplicación.

## ⚙️ Configuración

Actualiza la cadena de conexión en `Data/DatabaseConfig.cs`.

## 🚀 Cómo ejecutar

```bash
dotnet run
```

## 📁 Estructura del proyecto

```
03_SistemaVentas/
├── Models/
│   ├── Cliente.cs
│   ├── Producto.cs
│   ├── Venta.cs
│   └── DetalleVenta.cs
├── Data/
│   ├── DatabaseConfig.cs
│   ├── ClienteRepository.cs
│   ├── ProductoRepository.cs
│   └── VentaRepository.cs
├── UI/
│   └── Menu.cs
├── Reports/
│   └── TicketGenerator.cs
├── database/
│   └── ventas_db.sql
└── Program.cs
```

## 📚 Aprendizajes

- Transacciones SQL para operaciones multi-tabla
- Manejo de carrito de compra en memoria
- Generación de reportes agrupados por fecha
- Arquitectura en capas (Models / Data / UI / Reports)
- Cálculo de impuestos e IVA
