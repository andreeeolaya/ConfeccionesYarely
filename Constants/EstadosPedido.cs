namespace ConfeccionesYarely.Constants
{
    public static class EstadosPedido
    {
        public const string Recibido = "Recibido";
        public const string Cotizado = "Cotizado";
        public const string Confirmado = "Confirmado";
        public const string EnProduccion = "En producción";
        public const string ControlCalidad = "Control de calidad";
        public const string ListoParaEntrega = "Listo para entrega";
        public const string Entregado = "Entregado";
        public const string Cancelado = "Cancelado";

        public static readonly string[] Todos =
        {
            Recibido,
            Cotizado,
            Confirmado,
            EnProduccion,
            ControlCalidad,
            ListoParaEntrega,
            Entregado,
            Cancelado
        };
    }
}