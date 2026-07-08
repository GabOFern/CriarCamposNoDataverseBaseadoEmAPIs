using CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;

public sealed class DynamicsService : IDynamicsService, IDisposable
{
    private readonly ServiceClient _serviceClient;
    private readonly FieldOptions _fieldOptions;
    private readonly ILogger<DynamicsService> _logger;

    public DynamicsService(
        IOptions<DynamicsOptions> dynamicsOptions,
        IOptions<FieldOptions> fieldOptions,
        ILogger<DynamicsService> logger)
    {
        _fieldOptions = fieldOptions.Value;
        _logger = logger;

        _serviceClient = new ServiceClient(dynamicsOptions.Value.ConnectionString);
    }

    public string? LastError => _serviceClient?.LastError;

    public bool IsConnected() => _serviceClient is { IsReady: true };

    public async Task CreateFieldsFromJsonAsync(
        string entityName,
        string jsonInput,
        string prefix,
        string solutionUniqueName)
    {
        JObject jsonObject;
        try
        {
            jsonObject = JObject.Parse(jsonInput);
        }
        catch (JsonReaderException ex)
        {
            _logger.LogError(ex, "JSON inválido recebido da API");
            return;
        }

        var typeMapper = new FieldTypeMapper(_fieldOptions);
        int created = 0, skipped = 0, failed = 0;

        foreach (var property in jsonObject.Properties())
        {
            var fieldName = property.Name;
            var schemaName = prefix + fieldName.ToLower();
            var displayName = fieldName;
            var value = property.Value;

            var fieldType = typeMapper.ResolveType(value);
            if (fieldType is null)
            {
                _logger.LogWarning("Tipo JSON não suportado para o campo {Field}: {Type}", fieldName, value.Type);
                skipped++;
                continue;
            }

            try
            {
                var request = new FieldCreationRequest(entityName, schemaName, displayName, fieldType.Value, solutionUniqueName);
                var attributeId = await CreateAttributeAsync(request, typeMapper);

                if (!string.IsNullOrWhiteSpace(solutionUniqueName) && attributeId is not null)
                {
                    await AddComponentToSolutionAsync(attributeId.Value, solutionUniqueName);
                }

                created++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao criar o campo {Schema}", schemaName);
                failed++;
            }
        }

        _logger.LogInformation("Resumo: {Created} criados, {Skipped} ignorados, {Failed} com falha", created, skipped, failed);
    }

    private async Task<Guid?> CreateAttributeAsync(FieldCreationRequest request, FieldTypeMapper mapper)
    {
        AttributeMetadata attribute = request.Type switch
        {
            FieldType.Text => BuildStringAttribute(request, mapper.GetTextMaxLength()),
            FieldType.Memo => BuildMemoAttribute(request, mapper.GetMemoMaxLength()),
            FieldType.Integer => BuildIntegerAttribute(request),
            FieldType.Money => BuildMoneyAttribute(request, mapper),
            FieldType.DateTime => BuildDateTimeAttribute(request),
            _ => throw new InvalidOperationException($"Tipo de campo não suportado: {request.Type}")
        };

        _logger.LogInformation("[{Type}] Criando campo {Schema} em {Entity}",
            request.Type, request.SchemaName, request.EntityName);

        var createRequest = new CreateAttributeRequest
        {
            EntityName = request.EntityName,
            Attribute = attribute
        };

        var response = (CreateAttributeResponse)await _serviceClient.ExecuteAsync(createRequest);
        _logger.LogInformation("[{Type}] Campo {Schema} criado com sucesso", request.Type, request.SchemaName);
        return response.AttributeId;
    }

    private StringAttributeMetadata BuildStringAttribute(FieldCreationRequest request, int maxLength)
    {
        return new StringAttributeMetadata
        {
            SchemaName = request.SchemaName,
            DisplayName = BuildLabel(request.DisplayName),
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None),
            MaxLength = maxLength,
            Format = StringFormat.Text
        };
    }

    private MemoAttributeMetadata BuildMemoAttribute(FieldCreationRequest request, int maxLength)
    {
        return new MemoAttributeMetadata
        {
            SchemaName = request.SchemaName,
            DisplayName = BuildLabel(request.DisplayName),
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None),
            MaxLength = maxLength
        };
    }

    private IntegerAttributeMetadata BuildIntegerAttribute(FieldCreationRequest request)
    {
        return new IntegerAttributeMetadata
        {
            SchemaName = request.SchemaName,
            DisplayName = BuildLabel(request.DisplayName),
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None)
        };
    }

    private MoneyAttributeMetadata BuildMoneyAttribute(FieldCreationRequest request, FieldTypeMapper mapper)
    {
        return new MoneyAttributeMetadata
        {
            SchemaName = request.SchemaName,
            DisplayName = BuildLabel(request.DisplayName),
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None),
            Precision = mapper.GetMoneyPrecision(),
            MinValue = mapper.GetMoneyMin(),
            MaxValue = mapper.GetMoneyMax()
        };
    }

    private DateTimeAttributeMetadata BuildDateTimeAttribute(FieldCreationRequest request)
    {
        return new DateTimeAttributeMetadata
        {
            SchemaName = request.SchemaName,
            DisplayName = BuildLabel(request.DisplayName),
            RequiredLevel = new AttributeRequiredLevelManagedProperty(AttributeRequiredLevel.None),
            Format = DateTimeFormat.DateAndTime,
            DateTimeBehavior = DateTimeBehavior.UserLocal
        };
    }

    private Label BuildLabel(string text) => new(text, _fieldOptions.LocaleCode);

    public async Task PublishAllAttributesAsync(string entityName)
    {
        _logger.LogInformation("[Publish] Iniciando publicação dos atributos da entidade {Entity}", entityName);

        try
        {
            await _serviceClient.ExecuteAsync(new PublishAllXmlRequest());
            _logger.LogInformation("[Publish] Publicação dos atributos da entidade {Entity} concluída", entityName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Publish] Erro durante a publicação dos atributos");
        }
    }

    private async Task AddComponentToSolutionAsync(Guid componentId, string solutionUniqueName)
    {
        const int AttributeComponentType = 2;

        try
        {
            var request = new AddSolutionComponentRequest
            {
                ComponentId = componentId,
                ComponentType = AttributeComponentType,
                SolutionUniqueName = solutionUniqueName
            };

            await _serviceClient.ExecuteAsync(request);
            _logger.LogInformation("[Solution] Componente {ComponentId} adicionado à solução {Solution}",
                componentId, solutionUniqueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Solution] Erro ao adicionar componente {ComponentId} à solução {Solution}",
                componentId, solutionUniqueName);
        }
    }

    public void Dispose()
    {
        _serviceClient?.Dispose();
    }
}
