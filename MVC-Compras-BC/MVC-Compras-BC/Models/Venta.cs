using System;
using System.Collections.Generic;

namespace MVC_Compras_BC.Models;

public partial class Venta
{
    public int VentaId { get; set; }

    public int UsuarioId { get; set; }

    public DateTime? FechaVenta { get; set; }

    public decimal TotalVenta { get; set; }

    public DateTime? FechaCreacion { get; set; }

    public string? CreadoPor { get; set; }

    public DateTime? FechaModificacion { get; set; }

    public string? ModificadoPor { get; set; }

    public virtual ICollection<DetalleVenta> DetalleVenta { get; set; } = new List<DetalleVenta>();

    public virtual Usuario Usuario { get; set; } = null!;
}
