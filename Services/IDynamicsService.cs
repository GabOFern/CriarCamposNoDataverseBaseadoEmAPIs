namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;

public interface IDynamicsService
{
    bool IsConnected();
    string? LastError { get; }

    Task CreateFieldsFromJsonAsync(string entityName, string jsonInput, string prefix, string solutionUniqueName);

    Task PublishAllAttributesAsync(string entityName);
}
