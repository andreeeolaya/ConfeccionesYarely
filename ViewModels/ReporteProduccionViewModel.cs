namespace ConfeccionesYarely.ViewModels
{
    public class ReporteProduccionViewModel
    {
        public List<ReporteProduccionItemViewModel> Ordenes { get; set; } = new();

        public int TotalOrdenes => Ordenes.Count;

        public int TotalTareas =>
            Ordenes.Sum(o => o.TotalTareas);

        public int TareasCompletadas =>
            Ordenes.Sum(o => o.TareasCompletadas);

        public int TareasPendientes =>
            TotalTareas - TareasCompletadas;

        public double AvanceGeneral =>
            TotalTareas == 0
                ? 0
                : Ordenes.Sum(o => o.AvancePromedio * o.TotalTareas)
                    / TotalTareas;

        public int OrdenesSinResponsable =>
            Ordenes.Count(o => o.ResponsableId == null);
    }

    public class ReporteProduccionItemViewModel
    {
        public int Id { get; set; }

        public int PedidoId { get; set; }

        public string Cliente { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public int? ResponsableId { get; set; }

        public string Responsable { get; set; } = string.Empty;

        public DateTime FechaCreacion { get; set; }

        public DateTime? FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }

        public int TotalTareas { get; set; }

        public int TareasCompletadas { get; set; }

        public int TareasPendientes =>
            TotalTareas - TareasCompletadas;

        public int TareasAsignadas { get; set; }

        public double AvancePromedio { get; set; }
    }
}