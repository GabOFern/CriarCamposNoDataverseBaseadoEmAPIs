using System.Net.Http.Headers;
using System.Text;
using CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;

public sealed class ApiService : IApiService
{
    private readonly HttpClient _httpClient;
    private readonly ApiOptions _options;
    private readonly ILogger<ApiService> _logger;

    public ApiService(
        HttpClient httpClient,
        IOptions<ApiOptions> options,
        ILogger<ApiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        ConfigureBasicAuth();
    }

    private void ConfigureBasicAuth()
    {
        var credentials = $"{_options.Username}:{_options.Password}";
        var base64Credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes(credentials));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", base64Credentials);
    }

    public async Task<string?> GetJsonFromApiAsync(CancellationToken cancellationToken = default)
    {
        var fullUrl = string.Concat(_options.BaseUrl, _options.Endpoint);
        _logger.LogInformation("Fazendo requisição HTTP para {Url}", fullUrl);

        try
        {
            using var response = await _httpClient.GetAsync(_options.Endpoint, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Requisição HTTP falhou com status {StatusCode}", response.StatusCode);
                return null;
            }

            _logger.LogInformation("Requisição HTTP bem-sucedida");
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Erro na requisição HTTP");
            return null;
        }
    }
}
