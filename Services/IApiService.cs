namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;

public interface IApiService
{
    Task<string?> GetJsonFromApiAsync(CancellationToken cancellationToken = default);
}
