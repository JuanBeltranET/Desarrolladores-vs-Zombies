namespace Project2
{
    public sealed class UsuarioRegistrado
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public sealed class RegistroZombiePartida
    {
        public string Tipo { get; set; } = string.Empty;
        public int VidaActual { get; set; }
    }

    public sealed class RegistroDanoPartida
    {
        public int ValorDano { get; set; }
        public string ZonaImpacto { get; set; } = string.Empty;
        public string TipoZombie { get; set; } = string.Empty;
    }

    public sealed class RegistroEncuentroPartida
    {
        public int DistanciaInicial { get; set; }
        public string Resultado { get; set; } = string.Empty;
        public string TipoZombie { get; set; } = string.Empty;
    }

    public sealed class RegistroAccionPartida
    {
        // recurso_usado: 1=manzana, 2=pistola, 3=espada, 4=boost.
        // coordenadas codifica X * 1000 + Y para ajustarse al INT del esquema.
        public int RecursoUsado { get; set; }
        public int Coordenadas { get; set; }
    }
}
