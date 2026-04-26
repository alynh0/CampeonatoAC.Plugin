namespace CampeonatoAC.Plugin;

public class CampeonatoConfiguracao
{
    public Guid RodadaId { get; set; }
    public string TipoSessao { get; set; } = "Treino";
    public int DuracaoMinutos { get; set; } = 30;
    public string ApiUrl { get; set; } = "http://localhost:5000/api";
}