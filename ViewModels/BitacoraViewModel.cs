using Microsoft.AspNetCore.Mvc.Rendering;

namespace ConfeccionesYarely.ViewModels
{
    public class BitacoraViewModel
    {
        // FILTROS

        public DateTime? FechaDesde { get; set; }

        public DateTime? FechaHasta { get; set; }

        public int? UsuarioId { get; set; }

        public string? Modulo { get; set; }

        public string? Accion { get; set; }

        public string? Buscar { get; set; }

        // LISTAS DE SELECCIÓN

        public List<SelectListItem> Usuarios { get; set; } = new();

        public List<SelectListItem> Modulos { get; set; } = new();

        public List<SelectListItem> Acciones { get; set; } = new();

        // RESULTADOS

        public List<BitacoraItemViewModel> Registros { get; set; } = new();

        public int TotalRegistros { get; set; }

        public int TotalFiltrados { get; set; }

        public int TotalUsuarios { get; set; }

        public int TotalModulos { get; set; }

        // PAGINACIÓN

        public int PaginaActual { get; set; } = 1;

        public int RegistrosPorPagina { get; set; } = 20;

        public int TotalPaginas =>
            Math.Max(1, (int)Math.Ceiling(
                (double)TotalFiltrados / RegistrosPorPagina));

        public bool TienePaginaAnterior =>
            PaginaActual > 1;

        public bool TienePaginaSiguiente =>
            PaginaActual < TotalPaginas;

        public int DesdeRegistro =>
            TotalFiltrados == 0
                ? 0
                : (PaginaActual - 1) * RegistrosPorPagina + 1;

        public int HastaRegistro =>
            Math.Min(
                PaginaActual * RegistrosPorPagina,
                TotalFiltrados);

        public bool TieneFiltros =>
            FechaDesde.HasValue ||
            FechaHasta.HasValue ||
            UsuarioId.HasValue ||
            !string.IsNullOrWhiteSpace(Modulo) ||
            !string.IsNullOrWhiteSpace(Accion) ||
            !string.IsNullOrWhiteSpace(Buscar);
    }

    public class BitacoraItemViewModel
    {
        public int IdBitacora { get; set; }

        public int? IdUsuario { get; set; }

        public string Usuario { get; set; } = string.Empty;

        public string NombreUsuario { get; set; } = string.Empty;

        public string Accion { get; set; } = string.Empty;

        public string Modulo { get; set; } = string.Empty;

        public string? Descripcion { get; set; }

        public string? DireccionIp { get; set; }

        public DateTime FechaRegistro { get; set; }

        public DateTime FechaLocal =>
            FechaRegistro.AddHours(-5);
    }
}