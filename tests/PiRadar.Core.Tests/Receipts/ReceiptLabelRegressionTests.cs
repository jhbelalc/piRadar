using PiRadar.Core.Domain;
using PiRadar.Core.Receipts;

namespace PiRadar.Core.Tests.Receipts;

/// <summary>Regresiones de las etiquetas de comprobantes sobre recibos de tienda (datos inventados).</summary>
public class ReceiptLabelRegressionTests
{
    private static readonly DateOnly Today = new(2026, 9, 30);

    private static ReceiptParseResult Parse(params string[] rows) => ReceiptParser.Parse(rows, Today);

    [Fact]
    public void Card_slip_total_wins_over_amount_and_is_not_confirmed_by_it()
    {
        var result = Parse(
            "RESTAURANTE EL FOGON",
            "NIT 900123456-1",
            "MONTO $75.000",
            "PROPINA $7.500",
            "TOTAL $82.500");

        Assert.Equal(new Money(82500, Currency.COP), result.Total);
        Assert.False(result.TotalConfirmed);
    }

    [Fact]
    public void Store_header_starting_with_a_status_prefix_is_still_a_merchant()
    {
        var result = Parse(
            "EXITO SUBA",
            "ALMACENES EXITO S.A.",
            "NIT 890900608-9",
            "LECHE 4.500",
            "TOTAL 4.500");

        Assert.Contains(result.MerchantCandidates, m => m.Contains("Exito", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Labeled_merchant_named_like_a_status_prefix_is_kept()
    {
        var result = Parse(
            "Comprobante de pago",
            "Pagado a: Exito Suba",
            "Valor pagado: $ 20.000");

        Assert.Equal("Exito Suba", result.Merchant);
    }

    [Fact]
    public void Business_name_after_a_client_row_is_the_buyer_not_the_merchant()
    {
        var result = Parse(
            "PANADERIA LA ESPIGA",
            "NIT 900555444-3",
            "CLIENTE",
            "Razón Social: JUAN PEREZ",
            "TOTAL 12.000");

        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Perez", StringComparison.OrdinalIgnoreCase));
    }
}
