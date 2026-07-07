using CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;
using CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;
using CriarCamposBaseadoEmRetornoDeAPIDynamics.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>();
}

builder.Services
    .AddOptions<DynamicsOptions>()
    .Bind(builder.Configuration.GetSection(DynamicsOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<ApiOptions>()
    .Bind(builder.Configuration.GetSection(ApiOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<FieldOptions>()
    .Bind(builder.Configuration.GetSection(FieldOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<IApiService, ApiService>((sp, client) =>
{
    var apiOptions = sp.GetRequiredService<IOptions<ApiOptions>>().Value;
    if (!string.IsNullOrWhiteSpace(apiOptions.BaseUrl))
    {
        client.BaseAddress = new Uri(apiOptions.BaseUrl);
    }
});

builder.Services.AddScoped<IDynamicsService, DynamicsService>();

builder.Services.AddHostedService<FieldCreationWorker>();

var host = builder.Build();
host.Run();
