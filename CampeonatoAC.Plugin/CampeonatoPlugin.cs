using System.Net.Http.Json;
using AssettoServer.Network.Tcp;
using AssettoServer.Server;
using CampeonatoAC.Plugin.DTOs;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace CampeonatoAC.Plugin;

public class CampeonatoPlugin : IHostedService
{
    private readonly EntryCarManager _gerenciadorDeEntradas;
    private readonly PluginConfig _configuracao;
    private readonly HttpClient _http;
    private Guid? _sessaoAtiva;

    public CampeonatoPlugin(
        EntryCarManager gerenciadorDeEntradas,
        PluginConfig configuracao)
    {
        _gerenciadorDeEntradas = gerenciadorDeEntradas;
        _configuracao = configuracao;
        _http = new HttpClient();
        _http.BaseAddress = new Uri(_configuracao.UrlApi + "/");

        _gerenciadorDeEntradas.ClientConnected += AoPilotoConectar;
        _gerenciadorDeEntradas.ClientDisconnected += AoPilotoDesconectar;

        Log.Information("[CampeonatoAC] Plugin carregado. Rodada: {Id}", _configuracao.RodadaId);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await IniciarSessaoAsync();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_sessaoAtiva is null) return;

        try
        {
            var resposta = await _http.PostAsync(
                $"api/sessoes/{_sessaoAtiva}/encerrar",
                new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

            resposta.EnsureSuccessStatusCode();
            Log.Information("[CampeonatoAC] Sessão encerrada: {Id}", _sessaoAtiva);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[CampeonatoAC] Erro ao encerrar sessão.");
        }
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
                rodadaId       = _configuracao.RodadaId,
                tipo           = _configuracao.TipoSessao,
                duracaoMinutos = _configuracao.DuracaoMinutos,
                comecouEm      = DateTime.UtcNow
            };

            var resposta = await _http.PostAsJsonAsync("api/sessoes/iniciar", payload);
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
                sessaoId       = _sessaoAtiva,
                steamGuid      = cliente.Guid.ToString(),
                numeroDaVolta  = (int)numeroDaVolta,
                tempoDaVoltaMs = (int)e.Packet.LapTime,
                voltaValida    = e.Packet.Cuts == 0
            };

            await _http.PostAsJsonAsync("api/voltas", payload);

            Log.Debug("[CampeonatoAC] Volta registrada: {Nome} {Tempo}ms",
                cliente.Name, e.Packet.LapTime);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[CampeonatoAC] Erro ao registrar volta.");
        }
    }
}