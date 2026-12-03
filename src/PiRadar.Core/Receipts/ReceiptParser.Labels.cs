using System.Text.RegularExpressions;
using PiRadar.Core.Domain;

namespace PiRadar.Core.Receipts;

// Comprobantes de pago (bancos, pasarelas, planillas): la etiqueta y el valor van en la misma fila
// ("Valor pagado: $ 975.000") o en filas seguidas ("Destino del pago" / "APORTES FACIL OI").
// Las etiquetas se buscan al inicio de la fila, sobre el texto sin tildes ni mayúsculas, y de forma exacta
// para no cambiar lo que ya se lee de los recibos de tienda.
public static partial class ReceiptParser
{
    private static Regex Label(string pattern) =>
        new(@"^(?:" + pattern + @")(?![A-Z])\s*[:\-]?\s*", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Comercio. "PARA" solo con dos puntos o sola ("PARA LLEVAR" es otra cosa).
    private static readonly Regex[] MerchantLabels =
    [
        Label(@"DESTINO\s*DEL\s*PAGO"),
        Label(@"PAGADO\s*A"),
        Label(@"PARA(?=\s*:|\s*$)"),
        Label(@"DESTINATARIO"),
        Label(@"COMERCIO"),
        Label(@"RAZON\s*SOCIAL(?:\s+DEL\s+OPERADOR\s+DE\s+INFORMACION)?"),
    ];

    // Quien paga: nunca es el comercio.
    private static readonly Regex[] PayerLabels =
    [
        Label(@"REALIZADO\s*POR"), Label(@"NOMBRE"), Label(@"EMPRESA"), Label(@"TITULAR"), Label(@"ORIGEN(?=\s*:|\s*$)"),
        Label(@"CEDULA"), Label(@"DOCUMENTO"),
    ];

    // Descripción: (etiqueta, ¿puede ir en la fila siguiente?). "DESCRIPCION" sola solo en la misma fila: en los
    // recibos de tienda es el encabezado de la columna de productos.
    private static readonly (Regex Label, bool AllowNextRow)[] DescriptionLabels =
    [
        (Label(@"DESCRIPCION\s*DEL\s*PAGO"), true),
        (Label(@"MOTIVO"), true),
        (Label(@"CONCEPTO"), true),
        (Label(@"DESCRIPCION(?!\s*DEL\s*PAGO)"), false),
    ];

    // Estados, títulos y secciones de un comprobante (texto compacto, al inicio de la fila).
    private static readonly string[] NonMerchantStarts =
    [
        "PAGOPENDIENTE", "TRANSACCIONAPROBADA", "TRANSACCIONEXITOSA", "TRANSACCIONRECHAZADA", "PAGOEXITOSO",
        "PAGOAPROBADO", "COMPROBANTE", "VALORPAGADO", "ESTADO", "DATOSDELMOVIMIENTO", "MEDIODEPAGO",
        "DESCARGAR", "IRALINICIO", "REFERENCIA",
    ];

    // Estados que son toda la fila: por prefijo ocultarían comercios como "EXITO SUBA" ("EXITOSUBA").
    private static readonly HashSet<string> StatusWords = new(StringComparer.Ordinal)
    {
        "APROBADO", "APROBADA", "RECHAZADO", "RECHAZADA", "PENDIENTE", "EXITOSO", "EXITOSA", "EXITOSAMENTE",
    };

    private static readonly Regex TotalLabel = Label(
        @"VALOR\s*PAGADO|VALOR\s*TRANSFERIDO|VALOR\s*DEL\s*PAGO|MONTO|VALOR|TOTAL");

    /// <summary>
    /// Texto original después de la etiqueta hallada en <c>Folded</c>. Si el plegado cambió la longitud (tildes que el
    /// OCR entregó como caracteres combinados), se corta el texto plegado para no partir el valor en otro punto.
    /// </summary>
    private static string TextAfter(Line line, int labelLength)
    {
        var source = line.Text.Length == line.Folded.Length ? line.Text : line.Folded;
        return labelLength < source.Length ? source[labelLength..] : string.Empty;
    }

    private static bool IsStatusText(string compact) =>
        StatusWords.Contains(compact) || NonMerchantStarts.Any(s => compact.StartsWith(s, StringComparison.Ordinal));

    private static bool IsKnownLabel(Line line) =>
        IsStatusText(line.Compact)
        || MerchantLabels.Any(r => r.IsMatch(line.Folded))
        || PayerLabels.Any(r => r.IsMatch(line.Folded))
        || DescriptionLabels.Any(d => d.Label.IsMatch(line.Folded));

    /// <summary>Valor de la etiqueta: lo que sigue en la misma fila o, si la fila es solo la etiqueta, la fila siguiente.</summary>
    private static string? LabelValue(List<Line> lines, Line line, Regex label, bool allowNextRow)
    {
        var m = label.Match(line.Folded);
        if (!m.Success)
        {
            return null;
        }

        var rest = TextAfter(line, m.Length).Trim(' ', ':', '-', '\t');
        if (rest.Length > 0)
        {
            return rest;
        }

        if (!allowNextRow || line.Index + 1 >= lines.Count)
        {
            return null;
        }

        var next = lines[line.Index + 1];
        return IsKnownLabel(next) ? null : next.Text;
    }

    private static IReadOnlyList<string> FindLabeledMerchants(List<Line> lines)
    {
        var result = new List<string>();
        var buyerSeen = false;
        foreach (var line in lines)
        {
            foreach (var label in MerchantLabels)
            {
                // "Razón social" después de CLIENTE/ADQUIRIENTE/... es la del comprador, no la del comercio.
                if (buyerSeen && label.ToString().Contains("SOCIAL", StringComparison.Ordinal) && label.IsMatch(line.Folded))
                {
                    break;
                }

                if (LabelValue(lines, line, label, allowNextRow: true) is not { } value)
                {
                    continue;
                }

                if (IsStatusText(TextNormalizer.Compact(value)) || CleanName(value) is not { } name)
                {
                    break;
                }

                name = StripLegalSuffix(name);
                if (name.Count(char.IsLetter) >= 3)
                {
                    result.Add(LabeledTitleCase(name));
                }

                break;
            }

            buyerSeen |= line.Has("CLIENTE", "ADQUIRIENTE", "COMPRADOR", "SENOR");
        }

        return result;
    }

    /// <summary>Mayúsculas iniciales como siempre, pero una sigla de 2 letras escrita en mayúsculas se respeta ("OI").</summary>
    private static string LabeledTitleCase(string name)
    {
        var original = name.Split(' ');
        var words = TitleCase(name).Split(' ');
        for (var i = 1; i < words.Length && i < original.Length; i++)
        {
            if (original[i].Length == 2 && original[i].All(char.IsUpper) && !LowercaseConnectors.Contains(words[i]))
            {
                words[i] = original[i];
            }
        }

        return string.Join(' ', words);
    }

    /// <summary>Filas que nunca son el comercio: estados, títulos, quien paga y la fila siguiente a una etiqueta sola.</summary>
    private static HashSet<int> NonMerchantRows(List<Line> lines)
    {
        var rows = new HashSet<int>();
        foreach (var line in lines)
        {
            if (IsStatusText(line.Compact))
            {
                rows.Add(line.Index);
            }

            foreach (var label in PayerLabels)
            {
                var m = label.Match(line.Folded);
                if (!m.Success)
                {
                    continue;
                }

                rows.Add(line.Index);
                if (TextAfter(line, m.Length).Trim().Length == 0)
                {
                    rows.Add(line.Index + 1);
                }

                break;
            }
        }

        return rows;
    }

    private static string? FindDescription(List<Line> lines)
    {
        foreach (var line in lines)
        {
            foreach (var (label, allowNextRow) in DescriptionLabels)
            {
                if (!label.IsMatch(line.Folded))
                {
                    continue;
                }

                var value = LabelValue(lines, line, label, allowNextRow)?.Trim();
                if (value is { Length: >= 2 and <= 200 } && IsPlainDescription(value))
                {
                    return value;
                }

                break;
            }
        }

        return null;
    }

    /// <summary>Descarta encabezados de columnas ("DESCRIPCION CANT VALOR") y filas que son solo montos.</summary>
    private static bool IsPlainDescription(string value)
    {
        var compact = TextNormalizer.Compact(value);
        return compact.Length >= 2
            && !TextNormalizer.ContainsAny(compact, "CANT", "PRECIO", "VALOR", "UNIT", "TOTAL")
            && AmountParser.Find(value).Count < 2;
    }

    private sealed record LabeledAmount(decimal Value, bool IsTotalWord, bool Strong);

    /// <summary>Montos que siguen a una etiqueta de total ("Valor pagado: $ 975.000", "Total COP 468.900,00").</summary>
    private static List<LabeledAmount> FindLabeledAmounts(List<Line> lines, Currency currency)
    {
        var result = new List<LabeledAmount>();
        foreach (var line in lines)
        {
            if (line.Has(TotalExclusions) || line.HasEnglishExclusion)
            {
                continue;
            }

            var m = TotalLabel.Match(line.Folded);
            if (!m.Success)
            {
                continue;
            }

            var rest = TextAfter(line, m.Length);
            rest = CurrencyCode().Replace(rest, " ").Trim(' ', ':', '-', '\t');

            AmountToken? amount = null;
            if (rest.Length == 0)
            {
                // "VALOR" solo es el encabezado de una columna en los recibos de tienda: ahí no se mira la fila siguiente.
                if (TextNormalizer.Compact(m.Value) != "VALOR" && line.Index + 1 < lines.Count && lines[line.Index + 1].IsAmountOnly)
                {
                    amount = lines[line.Index + 1].Amounts[0];
                }
            }
            else if (AmountParser.Find(rest) is { Count: 1 or 2 } found
                && !rest.AsSpan(0, found[0].Start).ContainsAnyExceptInRange('\0', '@')
                && rest[(found[0].Start + found[0].Length)..].Count(char.IsLetter) <= 2)
            {
                amount = found[0];
            }

            if (amount is { } a && IsPlausible(a.Value, currency))
            {
                var label = TextNormalizer.Compact(m.Value);
                result.Add(new LabeledAmount(a.Value, label.StartsWith("TOTAL", StringComparison.Ordinal),
                    label is "VALORPAGADO" or "VALORTRANSFERIDO" or "VALORDELPAGO"));
            }
        }

        return result;
    }
}
