namespace ConfeccionesYarely.ViewModels
{
    public class ReporteComprasViewModel
    {
        public List<ReporteCompraItemViewModel> Compras { get; set; } = new();

        public int TotalProveedoresRegistrados { get; set; }

        public int TotalCompras => Compras.Count;

        public int ProveedoresConCompras =>
            Compras.Select(c => c.ProveedorId)
                   .Distinct()
                   .Count();

        public decimal ImporteTotalCompras =>
            Compras.Sum(c => c.Total);

        public int TotalDetalles =>
            Compras.Sum(c => c.Detalles.Count);

        public int MaterialesAdquiridos =>
            Compras.SelectMany(c => c.Detalles)
                   .Select(d => d.MaterialId)
                   .Distinct()
                   .Count();

        public int TotalMovimientos =>
            Compras.Sum(c => c.Movimientos.Count);

        public int ComprasConsistentes =>
            Compras.Count(c => c.EsConsistente);

        public int ComprasInconsistentes =>
            Compras.Count(c => !c.EsConsistente);
    }

    public class ReporteCompraItemViewModel
    {
        public int Id { get; set; }

        public int ProveedorId { get; set; }

        public string Proveedor { get; set; } = string.Empty;

        public DateTime FechaCompra { get; set; }

        public string Estado { get; set; } = string.Empty;

        public decimal Total { get; set; }

        public string? Observaciones { get; set; }

        public List<ReporteDetalleCompraViewModel> Detalles { get; set; } = new();

        public List<ReporteMovimientoCompraViewModel> Movimientos { get; set; } = new();

        public decimal TotalCalculado =>
            Detalles.Sum(d => d.SubtotalCalculado);

        public bool SubtotalesCorrectos =>
            Detalles.Any() &&
            Detalles.All(d => d.EsConsistente);

        public bool TotalCorrecto =>
            Total == TotalCalculado &&
            Total == Detalles.Sum(d => d.Subtotal);

        public bool MovimientosCorrectos
        {
            get
            {
                if (!Detalles.Any() || !Movimientos.Any())
                    return false;

                if (Movimientos.Count != Detalles.Count)
                    return false;

                if (Movimientos.Any(m =>
                    m.Tipo != "Entrada" ||
                    m.Cantidad <= 0 ||
                    m.StockAnterior < 0 ||
                    m.StockNuevo != m.StockAnterior + m.Cantidad ||
                    m.OrdenProduccionId.HasValue))
                {
                    return false;
                }

                var esperados = Detalles
                    .GroupBy(d => new
                    {
                        d.MaterialId,
                        d.Cantidad
                    })
                    .ToDictionary(g => g.Key, g => g.Count());

                var registrados = Movimientos
                    .GroupBy(m => new
                    {
                        m.MaterialId,
                        m.Cantidad
                    })
                    .ToDictionary(g => g.Key, g => g.Count());

                return esperados.Count == registrados.Count &&
                    esperados.All(e =>
                        registrados.TryGetValue(e.Key, out var cantidad) &&
                        cantidad == e.Value);
            }
        }

        public bool EsConsistente =>
            SubtotalesCorrectos &&
            TotalCorrecto &&
            MovimientosCorrectos;
    }

    public class ReporteDetalleCompraViewModel
    {
        public int MaterialId { get; set; }

        public string Material { get; set; } = string.Empty;

        public string UnidadMedida { get; set; } = string.Empty;

        public decimal Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal Subtotal { get; set; }

        public decimal SubtotalCalculado =>
            Math.Round(Cantidad * PrecioUnitario, 2);

        public bool EsConsistente =>
            Cantidad > 0 &&
            PrecioUnitario > 0 &&
            Subtotal == SubtotalCalculado;
    }

    public class ReporteMovimientoCompraViewModel
    {
        public int MaterialId { get; set; }

        public string Tipo { get; set; } = string.Empty;

        public decimal Cantidad { get; set; }

        public decimal StockAnterior { get; set; }

        public decimal StockNuevo { get; set; }

        public int? OrdenProduccionId { get; set; }
    }
}