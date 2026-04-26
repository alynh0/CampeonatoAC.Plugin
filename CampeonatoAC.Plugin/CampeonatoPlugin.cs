using System.Net.Http.Json;
using AssettoServer.Network.Tcp;
using AssettoServer.Server;
using CampeonatoAC.Plugin.DTOs;
using Serilog;

namespace CampeonatoAC.Plugin;

public class CampeonatoPlugin
{
    private readonly EntryCarManager _gerenciadorDeEntradas;
    private readonly CampeonatoConfiguracao _configuracao;
    private readonly HttpClient _http;
    private Guid? _sessaoAtiva;

    public CampeonatoPlugin(
        EntryCarManager gerenciadorDeEntradas,
        CampeonatoConfiguracao configuracao)
    {
        _gerenciadorDeEntradas = gerenciadorDeEntradas;
        _configuracao = configuracao;
        _http = new HttpClient();
        _http.BaseAddress = new Uri(_configuracao.ApiUrl);

        _gerenciadorDeEntradas.ClientConnected += AoPilotoConectar;
        _gerenciadorDeEntradas.ClientDisconnected += AoPilotoDesconectar;

        _ = IniciarSessaoAsync();

        Log.Information("[CampeonatoAC] Plugin carregado. Rodada: {Id}", _configuracao.RodadaId);
    }

    private void AoPilotoConectar(ACTcpClient cliente, EventArgs args)
    {
        cliente.LapCompleted += AoCompletarVolta;
        Log.Information("[CampeonatoAC] Piloto conectado: {Nome}", cliente.Name);
    }

    private void AoPilotoDesconectar(ACTcpClient cliente, EventArgs args)
    {
        cliente.LapCompleted -= AoCompletarVolta;
    }

    private async Task IniciarSessaoAsync()
    {
        try
        {
            var payload = new
            {
                rodadaId = _configuracao.RodadaId,
                tipo = _configuracao.TipoSessao,
                duracaoMinutos = _configuracao.DuracaoMinutos,
                comecouEm = DateTime.UtcNow
            };

            var resposta = await _http.PostAsJsonAsync("/sessoes/iniciar", payload);
            resposta.EnsureSuccessStatusCode();

            var sessao = await resposta.Content.ReadFromJsonAsync<SessaoDto>();
            _sessaoAtiva = sessao?.Id;

            Log.Information("[CampeonatoAC] Sessão iniciada: {Id}", _sessaoAtiva);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[CampeonatoAC] Erro ao iniciar sessão.");
        }
    }

    private async void AoCompletarVolta(ACTcpClient cliente, LapCompletedEventArgs e)
    {
        if (_sessaoAtiva is null || e.Packet.LapTime == 0) return;

        try
        {
            var lapDoCliente = e.Packet.Laps?
                .FirstOrDefault(l => l.SessionId == cliente.SessionId);

            var numeroDaVolta = lapDoCliente?.NumLaps ?? 0;

            var payload = new
            {
                sessaoId = _sessaoAtiva,
                steamGuid = cliente.Guid.ToString(),
                numeroDaVolta = (int)numeroDaVolta,
                tempoDaVoltaMs = (int)e.Packet.LapTime,
                voltaValida = e.Packet.Cuts == 0
            };

            await _http.PostAsJsonAsync("/voltas", payload);

            Log.Debug("[CampeonatoAC] Volta registrada: {Nome} {Tempo}ms",
                cliente.Name, e.Packet.LapTime);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[CampeonatoAC] Erro ao registrar volta.");
        }
    }
}