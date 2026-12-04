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
    public void Australian_cafe_with_dollar_sign_stays_aud()
    {
        var result = ReceiptParser.Parse(
            ["BONDI FLAT WHITE", "Flat white 4.50", "Eggs on toast 14.00", "TOTAL $18.50", "GST incl. 1.68", "Thank you"],
            Today, Currency.AUD);

        Assert.Equal(Currency.AUD, result.Currency);
        Assert.Equal(new Money(1850, Currency.AUD), result.Total);
    }

    [Fact]
    public void Japanese_receipt_in_yen()
    {
        var result = ReceiptParser.Parse(["コーヒー店", "コーヒー ¥480", "ケーキ ¥800", "合計 ¥1,280"], Today, Currency.JPY);

        Assert.Equal(Currency.JPY, result.Currency);
        Assert.Equal(new Money(1280, Currency.JPY), result.Total);
    }

    [Fact]
    public void Chinese_receipt_in_yuan()
    {
        var result = ReceiptParser.Parse(["茶馆", "绿茶 ¥28.00", "点心 ¥28.00", "合计 ¥56.00"], Today, Currency.CNY);

        Assert.Equal(Currency.CNY, result.Currency);
        Assert.Equal(new Money(5600, Currency.CNY), result.Total);
    }

    [Fact]
    public void Bare_yen_sign_is_yen_unless_the_fallback_is_yuan()
    {
        string[] rows = ["SHOP", "Tea ¥30.00", "TOTAL ¥30.00"];

        Assert.Equal(Currency.JPY, ReceiptParser.Parse(rows, Today, Currency.USD).Currency);
        Assert.Equal(Currency.CNY, ReceiptParser.Parse(rows, Today, Currency.CNY).Currency);
    }

    [Fact]
    public void Israeli_receipt_in_shekels_with_any_fallback()
    {
        string[] rows = ["בית קפה", "קפה ₪18.00", "עוגה ₪24.90", "סה\"כ ₪42.90"];

        Assert.Equal(Currency.ILS, ReceiptParser.Parse(rows, Today, Currency.USD).Currency);
        var result = ReceiptParser.Parse(rows, Today, Currency.EUR);
        Assert.Equal(Currency.ILS, result.Currency);
        Assert.Equal(new Money(4290, Currency.ILS), result.Total);
    }

    [Fact]
    public void Explicit_usd_beats_an_aud_fallback()
    {
        var result = ReceiptParser.Parse(["DINER", "Burger 12.00", "Tax 1.00", "TOTAL USD 13.00"], Today, Currency.AUD);

        Assert.Equal(Currency.USD, result.Currency);
        Assert.Equal(new Money(1300, Currency.USD), result.Total);
    }

    [Fact]
    public void Letters_before_the_dollar_sign_are_not_an_australian_sign()
    {
        Assert.Equal(Currency.USD, ReceiptParser.Parse(["SHOP", "VISA$12.50", "TOTAL 12.50"], Today, Currency.USD).Currency);

        var pizza = ReceiptParser.Parse(["SHOP", "PIZZA$5.00", "TOTAL USD 12.50"], Today, Currency.COP);
        Assert.Equal(Currency.USD, pizza.Currency);

        var colombian = ReceiptParser.Parse(["SUBTOTAL $ 50.000", "PROPINA$ 5.000", "TOTAL A PAGAR $ 55.000"], Today, Currency.COP);
        Assert.Equal(Currency.COP, colombian.Currency);
        Assert.Equal(new Money(55000, Currency.COP), colombian.Total);
    }

    [Fact]
    public void Real_australian_sign_is_still_aud_and_explicit_usd_wins()
    {
        Assert.Equal(Currency.AUD, ReceiptParser.Parse(["CAFE", "Latte A$4.50", "TOTAL A$4.50"], Today, Currency.USD).Currency);
        Assert.Equal(Currency.USD, ReceiptParser.Parse(["CAFE", "Latte A$4.50", "TOTAL USD 4.50"], Today, Currency.AUD).Currency);
        Assert.Equal(Currency.USD, ReceiptParser.Parse(["CAFE", "Latte CA$4.50", "TOTAL US$ 4.50"], Today, Currency.AUD).Currency);
    }

    [Fact]
    public void Amount_attached_to_letters_before_the_sign_is_still_read()
    {
        var found = AmountParser.Find("VISA$12.50");

        Assert.Equal(12.50m, Assert.Single(found).Value);
    }

    [Fact]
    public void Receipt_without_clues_follows_a_euro_fallback()
    {
        var result = ReceiptParser.Parse(["CORNER CAFE", "Latte 4.50", "Muffin 3.25", "TOTAL 7.75"], Today, Currency.EUR);

        Assert.Equal(Currency.EUR, result.Currency);
        Assert.Equal(new Money(775, Currency.EUR), result.Total);
    }

    [Fact]
    public void Us_sign_attached_to_a_word_does_not_make_the_receipt_usd()
    {
        var result = ReceiptParser.Parse(["SUBTOTAL $ 50.000", "BONO PLUS$ 5.000", "TOTAL A PAGAR $ 55.000"], Today, Currency.COP);

        Assert.Equal(Currency.COP, result.Currency);
    }
}
