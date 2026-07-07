using System.ComponentModel.DataAnnotations;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;

public sealed class ApiOptions
{
    public const string SectionName = "Api";

    [Required]
    [Url]
    public string BaseUrl { get; init; } = string.Empty;

    [Required]
    public string Endpoint { get; init; } = string.Empty;

    [Required]
    public string Username { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}
