namespace CampeonatoAC.Plugin;

public class PluginConfig
{
    public Guid RodadaId { get; set; }
    public string TipoSessao { get; set; } = "Treino";
    public int DuracaoMinutos { get; set; } = 30;
    public string UrlApi { get; set; } = "http://localhost:5216/api";
}