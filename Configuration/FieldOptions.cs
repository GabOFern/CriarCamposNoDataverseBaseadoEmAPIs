using System.ComponentModel.DataAnnotations;

namespace CriarCamposBaseadoEmRetornoDeAPIDynamics.Configuration;

public sealed class FieldOptions
{
    public const string SectionName = "FieldOptions";

    [Range(1, 4000)]
    public int DefaultTextMaxLength { get; init; } = 100;

    [Range(1, 100000)]
    public int DefaultMemoMaxLength { get; init; } = 2000;

    [Range(0, 10)]
    public int MoneyPrecision { get; init; } = 8;

    [Range(0, 10)]
    public int MoneyScale { get; init; } = 2;

    public double MoneyMinValue { get; init; } = 0;

    public double MoneyMaxValue { get; init; } = 1_000_000;

    [Range(1, int.MaxValue)]
    public int LocaleCode { get; init; } = 1046;
}
