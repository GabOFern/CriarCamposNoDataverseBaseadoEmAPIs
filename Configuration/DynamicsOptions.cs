using System.ComponentModel.DataAnnotations;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;

public sealed class DynamicsOptions
{
    public const string SectionName = "Dynamics";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string SolutionUniqueName { get; init; } = string.Empty;

    [Required]
    public string EntityName { get; init; } = string.Empty;

    [Required]
    public string FieldPrefix { get; init; } = string.Empty;
}
