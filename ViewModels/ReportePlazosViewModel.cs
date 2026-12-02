namespace ConfeccionesYarely.ViewModels
{
    public class ReportePlazosViewModel
    {
        public DateTime FechaConsulta { get; set; }

        public List<ReportePlazoItemViewModel> Pedidos { get; set; } = new();

        public int TotalPedidos => Pedidos.Count;

        public int EntregadosATiempo =>
            Pedidos.Count(p => p.Cumplimiento == "A tiempo");

        public int EntregadosFueraPlazo =>
            Pedidos.Count(p => p.Cumplimiento == "Fuera de plazo");

        public int PendientesDentroPlazo =>
            Pedidos.Count(p => p.Cumplimiento == "Dentro del plazo" ||
                               p.Cumplimiento == "Próximo a vencer");

        public int PendientesVencidos =>
            Pedidos.Count(p => p.Cumplimiento == "Vencido");

        public int ProximosAVencer =>
            Pedidos.Count(p => p.Cumplimiento == "Próximo a vencer");

        public int Cancelados =>
            Pedidos.Count(p => p.Cumplimiento == "Cancelado");

        public int PorRevisar =>
            Pedidos.Count(p => p.Cumplimiento == "Revisar datos");

        public int TotalEntregados =>
            EntregadosATiempo + EntregadosFueraPlazo;

        public double PorcentajeCumplimiento =>
            TotalEntregados == 0
                ? 0
                : (double)EntregadosATiempo / TotalEntregados * 100;
    }

    public class ReportePlazoItemViewModel
    {
        public int Id { get; set; }

        public string Cliente { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public DateTime FechaProgramada { get; set; }

        public DateTime? FechaEntregaReal { get; set; }

        public DateTime FechaConsulta { get; set; }

        public int PrendasSolicitadas { get; set; }

        public int PrendasEntregadas { get; set; }

        public bool EntregaCompleta { get; set; }

        public int DiasDiferencia =>
            (FechaProgramada.Date -
             (FechaEntregaReal ?? FechaConsulta).Date).Days;

        public string Cumplimiento
        {
            get
            {
                if (Estado == "Cancelado")
                    return "Cancelado";

                if (EntregaCompleta && FechaEntregaReal.HasValue)
                {
                    return DiasDiferencia >= 0
                        ? "A tiempo"
                        : "Fuera de plazo";
                }

                if (Estado == "Entregado")
                    return "Revisar datos";

                if (DiasDiferencia < 0)
                    return "Vencido";

                if (DiasDiferencia <= 7)
                    return "Próximo a vencer";

                return "Dentro del plazo";
            }
        }

        public string ResumenDias
        {
            get
            {
                if (Cumplimiento == "Cancelado" ||
                    Cumplimiento == "Revisar datos")
                    return "-";

                if (FechaEntregaReal.HasValue)
                {
                    if (DiasDiferencia > 0)
                        return $"{DiasDiferencia} días de anticipación";

                    if (DiasDiferencia < 0)
                        return $"{Math.Abs(DiasDiferencia)} días de retraso";

                    return "Entregado en la fecha";
                }

                if (DiasDiferencia < 0)
                    return $"{Math.Abs(DiasDiferencia)} días vencidos";

                if (DiasDiferencia == 0)
                    return "Vence hoy";

                return $"{DiasDiferencia} días restantes";
            }
        }
    }
}