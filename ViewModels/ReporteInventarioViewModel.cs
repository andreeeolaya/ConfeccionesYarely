namespace ConfeccionesYarely.ViewModels
{
    public class ReporteInventarioViewModel
    {
        public List<ReporteMovimientoItemViewModel> Movimientos { get; set; } = new();

        public List<ReporteStockItemViewModel> Materiales { get; set; } = new();

        public int TotalMovimientos => Movimientos.Count;

        public int TotalEntradas =>
            Movimientos.Count(m => m.Tipo == "Entrada");

        public int TotalSalidas =>
            Movimientos.Count(m => m.Tipo == "Salida");

        public int TotalAjustes =>
            Movimientos.Count(m => m.Tipo == "Ajuste");

        public int MovimientosCompras =>
            Movimientos.Count(m => m.CompraId.HasValue);

        public int MovimientosProduccion =>
            Movimientos.Count(m => m.OrdenProduccionId.HasValue);

        public int MovimientosManuales =>
            Movimientos.Count(m =>
                !m.CompraId.HasValue &&
                !m.OrdenProduccionId.HasValue);

        public int MovimientosInconsistentes =>
            Movimientos.Count(m => !m.EsConsistente);

        public int MaterialesConsistentes =>
            Materiales.Count(m => m.EsConsistente);

        public int MaterialesInconsistentes =>
            Materiales.Count(m => !m.EsConsistente);
    }

    public class ReporteMovimientoItemViewModel
    {
        public int Id { get; set; }

        public int MaterialId { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Material { get; set; } = string.Empty;

        public string UnidadMedida { get; set; } = string.Empty;

        public string Tipo { get; set; } = string.Empty;

        public decimal Cantidad { get; set; }

        public decimal StockAnterior { get; set; }

        public decimal StockNuevo { get; set; }

        public DateTime Fecha { get; set; }

        public int? CompraId { get; set; }

        public int? OrdenProduccionId { get; set; }

        public string? Motivo { get; set; }

        public bool SecuenciaCorrecta { get; set; } = true;

        public decimal VariacionStock =>
            StockNuevo - StockAnterior;

        public string Origen
        {
            get
            {
                if (CompraId.HasValue)
                    return $"Compra #{CompraId}";

                if (OrdenProduccionId.HasValue)
                    return $"Producción #{OrdenProduccionId}";

                return "Manual";
            }
        }

        public bool EsConsistente
        {
            get
            {
                if (Cantidad <= 0 ||
                    StockAnterior < 0 ||
                    StockNuevo < 0 ||
                    !SecuenciaCorrecta)
                    return false;

                return Tipo switch
                {
                    "Entrada" =>
                        StockNuevo == StockAnterior + Cantidad,

                    "Salida" =>
                        StockNuevo == StockAnterior - Cantidad,

                    "Ajuste" =>
                        StockNuevo == Cantidad,

                    _ => false
                };
            }
        }
    }

    public class ReporteStockItemViewModel
    {
        public int Id { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string UnidadMedida { get; set; } = string.Empty;

        public decimal StockActual { get; set; }

        public decimal StockSegunMovimientos { get; set; }

        public int TotalMovimientos { get; set; }

        public bool HistorialConsistente { get; set; } = true;

        public decimal Diferencia =>
            StockActual - StockSegunMovimientos;

        public bool EsConsistente =>
            Diferencia == 0m && HistorialConsistente;
    }
}