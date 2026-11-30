namespace Terremotos.Dados;

/// <summary>Um evento do catálogo ComCat (só as colunas que a análise usa).</summary>
/// <param name="Tempo">Hora de origem, em UTC.</param>
/// <param name="Latitude">Graus (positivo ao norte).</param>
/// <param name="Longitude">Graus (positivo a leste).</param>
/// <param name="Profundidade">Profundidade do foco, em km.</param>
/// <param name="Magnitude">Magnitude como está no catálogo.</param>
/// <param name="TipoMagnitude">Escala da magnitude (mb, Mww, Mwr...).</param>
/// <param name="Id">Identificador do evento no ComCat.</param>
/// <param name="Local">Descrição do local, como no catálogo.</param>
/// <param name="Tipo">Tipo do evento (earthquake, volcanic eruption, nuclear explosion...).</param>
public sealed record Evento(
    DateTimeOffset Tempo,
    double Latitude,
    double Longitude,
    double Profundidade,
    double Magnitude,
    string TipoMagnitude,
    string Id,
    string Local,
    string Tipo)
{
    public bool EhTerremoto => Tipo == "earthquake";
}
