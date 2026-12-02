namespace ConfeccionesYarely.ViewModels
{
    public class ReporteMaterialesViewModel
    {
        public List<ReporteMaterialItemViewModel> Materiales { get; set; } = new();

        public int TotalMateriales => Materiales.Count;

        public int MaterialesActivos =>
            Materiales.Count(m => m.Activo);

        public int MaterialesInactivos =>
            Materiales.Count(m => !m.Activo);

        public int MaterialesStockBajo =>
            Materiales.Count(m =>
                m.Activo &&
                m.StockActual > 0 &&
                m.StockActual <= m.StockMinimo);

        public int MaterialesAgotados =>
            Materiales.Count(m =>
                m.Activo && m.StockActual <= 0);

        public decimal ValorInventario =>
            Materiales.Sum(m => m.ValorStock);

        public decimal CostoTotalConsumos =>
            Materiales.Sum(m => m.CostoConsumo);

        public int TotalRegistrosConsumo =>
            Materiales.Sum(m => m.NumeroConsumos);
    }

    public class ReporteMaterialItemViewModel
    {
        public int Id { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string UnidadMedida { get; set; } = string.Empty;

        public decimal StockActual { get; set; }

        public decimal StockMinimo { get; set; }

        public decimal CostoUnitario { get; set; }

        public bool Activo { get; set; }

        public decimal CantidadConsumida { get; set; }

        public decimal CostoConsumo { get; set; }

        public int NumeroConsumos { get; set; }

        public decimal ValorStock =>
            StockActual * CostoUnitario;

        public string EstadoStock
        {
            get
            {
                if (!Activo)
                    return "Inactivo";

                if (StockActual <= 0)
                    return "Agotado";

                if (StockActual <= StockMinimo)
                    return "Stock bajo";

                return "Disponible";
            }
        }
    }
}