using CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Newtonsoft.Json.Linq;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Services;

internal enum FieldType
{
    Text,
    Memo,
    Integer,
    Money,
    DateTime
}

internal sealed record FieldCreationRequest(
    string EntityName,
    string SchemaName,
    string DisplayName,
    FieldType Type,
    string SolutionUniqueName);

internal sealed class FieldTypeMapper
{
    private readonly FieldOptions _options;

    public FieldTypeMapper(FieldOptions options)
    {
        _options = options;
    }

    public FieldType? ResolveType(JToken value)
    {
        return value.Type switch
        {
            JTokenType.Array => FieldType.Memo,
            JTokenType.Integer => FieldType.Integer,
            JTokenType.Float => FieldType.Money,
            JTokenType.String when DateTime.TryParse(value.ToString(), out _) => FieldType.DateTime,
            JTokenType.String => FieldType.Text,
            JTokenType.Null => FieldType.Text,
            _ => null
        };
    }

    public int GetTextMaxLength() => _options.DefaultTextMaxLength;
    public int GetMemoMaxLength() => _options.DefaultMemoMaxLength;
    public int GetMoneyPrecision() => _options.MoneyPrecision;
    public int GetMoneyScale() => _options.MoneyScale;
    public double GetMoneyMin() => _options.MoneyMinValue;
    public double GetMoneyMax() => _options.MoneyMaxValue;
    public int GetLocale() => _options.LocaleCode;
}
