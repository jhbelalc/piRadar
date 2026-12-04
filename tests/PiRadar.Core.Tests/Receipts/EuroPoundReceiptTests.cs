using PiRadar.Core.Domain;
using PiRadar.Core.Receipts;

namespace PiRadar.Core.Tests.Receipts;

/// <summary>Recibos en euros y libras: inventados (datos ficticios).</summary>
public class EuroPoundReceiptTests
{
    private static readonly DateOnly Today = new(2026, 9, 30);

    [Fact]
    public void Spanish_cafe_ticket_in_euros()
    {
        var result = ReceiptParser.Parse(
            ["CAFETERIA EL ROBLE", "C/ Mayor 12, Madrid", "Cafe con leche 1,80", "Tostada 2,70", "TOTAL 12,50 €", "29/09/2026"],
            Today, Currency.COP);

        Assert.Equal(Currency.EUR, result.Currency);
        Assert.Equal(new Money(1250, Currency.EUR), result.Total);
    }

    [Fact]
    public void Euro_symbol_attached_to_the_amount()
    {
        var result = ReceiptParser.Parse(["PANADERIA SOL", "Pan 3,20", "TOTAL 12,50€"], Today, Currency.USD);

        Assert.Equal(Currency.EUR, result.Currency);
        Assert.Equal(new Money(1250, Currency.EUR), result.Total);
    }

    [Fact]
    public void English_uk_receipt_in_pounds()
    {
        var result = ReceiptParser.Parse(
            ["THE CORNER TEA ROOM", "Tea 2.20", "Scone 1.80", "VAT 0.70", "TOTAL £4.20", "29/09/2026"],
            Today, Currency.USD);

        Assert.Equal(Currency.GBP, result.Currency);
        Assert.Equal(new Money(420, Currency.GBP), result.Total);
    }

    [Fact]
    public void Receipt_with_nit_stays_cop_even_with_a_euro_sign()
    {
        var result = ReceiptParser.Parse(
            ["TIENDA LA ESQUINA S.A.S.", "NIT 900.123.456-8", "Cafe 5.000", "Nota 1 €", "TOTAL 12.000", "29/09/2026"],
            Today, Currency.EUR);

        Assert.Equal(Currency.COP, result.Currency);
    }

    [Fact]
    public void Receipt_without_clues_follows_a_euro_fallback()
    {
        var result = ReceiptParser.Parse(["CORNER CAFE", "Latte 4.50", "Muffin 3.25", "TOTAL 7.75"], Today, Currency.EUR);

        Assert.Equal(Currency.EUR, result.Currency);
        Assert.Equal(new Money(775, Currency.EUR), result.Total);
    }
}
