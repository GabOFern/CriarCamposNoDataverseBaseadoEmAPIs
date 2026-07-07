using CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;
using CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Workers;

public sealed class FieldCreationWorker : BackgroundService
{
    private readonly IApiService _apiService;
    private readonly IDynamicsService _dynamicsService;
    private readonly DynamicsOptions _dynamicsOptions;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<FieldCreationWorker> _logger;

    public FieldCreationWorker(
        IApiService apiService,
        IDynamicsService dynamicsService,
        IOptions<DynamicsOptions> dynamicsOptions,
        IHostApplicationLifetime lifetime,
        ILogger<FieldCreationWorker> logger)
    {
        _apiService = apiService;
        _dynamicsService = dynamicsService;
        _dynamicsOptions = dynamicsOptions.Value;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Iniciando processo de criação de campos no Dynamics a partir de uma requisição HTTP");

        try
        {
            if (!_dynamicsService.IsConnected())
            {
                _logger.LogError("Erro de conexão com o Dynamics: {Error}", _dynamicsService.LastError);
                _lifetime.StopApplication();
                return;
            }

            _logger.LogInformation("Conexão com o Dynamics realizada com sucesso");

            var jsonResponse = await _apiService.GetJsonFromApiAsync(stoppingToken);
            if (string.IsNullOrWhiteSpace(jsonResponse))
            {
                _logger.LogWarning("Nenhum dado retornado da API");
                return;
            }

            await _dynamicsService.CreateFieldsFromJsonAsync(
                _dynamicsOptions.EntityName,
                jsonResponse,
                _dynamicsOptions.FieldPrefix,
                _dynamicsOptions.SolutionUniqueName);

            await _dynamicsService.PublishAllAttributesAsync(_dynamicsOptions.EntityName);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Operação cancelada");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro no processo");
        }
        finally
        {
            _logger.LogInformation("Processo concluído");
            _lifetime.StopApplication();
        }
    }
}
