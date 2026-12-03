using PiRadar.Core.Domain;
using PiRadar.Core.Receipts;

namespace PiRadar.Core.Tests.Receipts;

/// <summary>
/// Comprobantes de pago en PDF (bancos, pasarelas, planillas), leídos con OCR tras dibujar la página. Son cinco reales
/// <b>anonimizados</b>: nombres, documentos, bancos, comercios, referencias, montos y fechas son ficticios; solo se
/// conservan la forma y el orden de las filas. A diferencia de un recibo de tienda, la etiqueta y el valor pueden ir en
/// la misma fila ("Valor pagado: $ 975.000") o en filas seguidas ("Valor pagado" / "$412.300,00"); el comercio viene
/// etiquetado ("Destino del pago", "Razón Social") y aparece el nombre de quien paga, que nunca es el comercio.
/// </summary>
public class BankReceiptTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    private static ReceiptParseResult Parse(string[] rows) => ReceiptParser.Parse(rows, Today, Currency.COP);

    private static DateTime? Date(ReceiptParseResult r) => r.Date;

    [Fact]
    public void Social_security_form_receipt_with_label_value_table()
    {
        var result = Parse(
        [
            "Transacción Aprobada",
            "Su planilla ha sido enviada y pagada con éxito. Por favor imprima este comprobante como",
            "soporte del envío y pago de su planilla. AportesFacil.",
            "Información de la Planilla Pagada",
            "Nit de comercio Operador de Información 900123456-8",
            "Razón Social del Operador de Información APORTES FACIL S.A.",
            "Descripción Pago de Aportes",
            "Fecha 2026-11-18, 08:10:52 AM",
            "Periodo de Cotización Otros Riesgos octubre de 2026",
            "Periodo de Cotización Para Salud octubre de 2026",
            "Empresa CARLOS ANDRES RUIZ MORA",
            "CEDULA CIUDADANIA CC 10203040",
            "Código Sucursal (Nombre) ()",
            "Referencia de Pago/ Número Planilla 5551234567",
            "Tipo de Planilla",
            "Número Transacción Bancaria/ CUS 777000111",
            "Banco (1099) - BANCO DOS",
            "Valor $ 412.300",
            "Estado de la Transacción Aprobada",
            "Dirección IP de Origen www.aportesfacil.example",
            "Nit Código Administradora Número Afiliados Valor sin Mora Total Intéreses Mora",
            "N900000001 25-14 FONDO PENSIONES $226.800 $0",
            "N800000002 EPS999 EPS SALUD $177.100",
            "N890000003 CCF99 CAJA FAMILIAR $ 8.400",
            "SubTotales: $ 412.300 S403,900",
            "Total a Pagar:",
            "Líneas de Servicio: Ciudad Uno 601 0000000 - Ciudad Dos: 602 0000000 - Resto del País: 018000 000 000",
            "APORTES FACIL S.A. no se hace responsable de las planillas y pagos realizados a través de otros operadores",
            "Antes de imprimir, asegúrese que sea realmente necesario.",
        ]);

        Assert.Equal(new Money(412_300, Currency.COP), result.Total);
        Assert.True(result.TotalConfirmed);
        Assert.Equal(new DateTime(2026, 11, 18, 8, 10, 52), Date(result));
        Assert.True(result.HasTime);
        Assert.Equal("900123456-8", result.TaxId);
        Assert.True(result.TaxIdVerified);
        Assert.Equal("Aportes Facil", result.Merchant);
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Ruiz", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Pago de Aportes", result.Description);
    }

    [Fact]
    public void Online_payment_receipt_with_inline_labels_never_proposes_the_payer()
    {
        var result = Parse(
        [
            "Banco Uno",
            "Comprobante Gpse",
            "de transacción en línea",
            "Realizado por: ANA MARIA PEREZ GOMEZ",
            "Descripción del pago: Pago a través de Oficinas",
            "Nro. de referencia: 02",
            "Nro. de referencia 2: 200000012345",
            "Nro. de referencia 3: 1000000001",
            "Fecha y hora de la transacción: Miercoles, 9 de Junio de 2021 11:45:07 AM",
            "Nro. de comprobante: 0000011111",
            "Valor pagado: $ 975.000",
            "Esta transacción será efectiva dentro de las siguientes 5 horas hábiles.",
            "Banco Uno S.A.",
            "Comuníquese con nuestra Sucursal Telefónica Banco Uno: Ciudad Uno 000 0000 - Ciudad Dos 000 0000",
            "01 800 00 00000 - Sucursales Telefónicas en el exterior: 900 000 000, en",
            "caso de recibir una alerta o notificación de una transacción que presenta alguna irregularidad",
            "Banco Uno nunca le solicitará sus datos personales o de sus productos bancarios mediante vínculos de correo electrónico.",
        ]);

        Assert.Equal(new Money(975_000, Currency.COP), result.Total);
        Assert.True(result.TotalConfirmed);
        Assert.Equal(new DateTime(2021, 6, 9, 11, 45, 7), Date(result));
        Assert.True(result.HasTime);
        Assert.Null(result.TaxId);
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Perez", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Pago a través de Oficinas", result.Description);
    }

    [Fact]
    public void Bank_payment_receipt_with_label_and_value_on_separate_rows()
    {
        var result = Parse(
        [
            "#BANCO DOS",
            "Comprobante de pago",
            "Valor pagado",
            "$412.300,00",
            "Estado de la transacción",
            "Aprobado",
            "Costo de la transacción",
            "$0,00",
            "Código CUS",
            "777000111",
            "Número de aprobación",
            "0111",
            "Datos del movimiento",
            "Fecha",
            "18/11/2026 - 8:12 a.m.",
            "Destino del pago",
            "APORTES FACIL OI",
            "Motivo",
            "Pago de Seguridad Social",
            "Dirección IP",
            "10.0.0.25",
            "Referencias",
            "Referencia 1",
            "172.16.0.10",
            "Referencia 2",
            "CC",
            "Referencia 3",
            "10203040",
            "© Banco Dos S.A. todos los derechos reservados - 2026",
        ]);

        Assert.Equal(new Money(412_300, Currency.COP), result.Total);
        Assert.True(result.TotalConfirmed);
        Assert.Equal(new DateTime(2026, 11, 18, 8, 12, 0), Date(result));
        Assert.True(result.HasTime);
        Assert.Equal("Aportes Facil OI", result.Merchant);
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Aprobado", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Pago de Seguridad Social", result.Description);
    }

    [Fact]
    public void Bank_payment_receipt_to_a_payment_gateway()
    {
        var result = Parse(
        [
            "#BANCO DOS",
            "Comprobante de pago",
            "Valor pagado",
            "$468.900,00",
            "Estado de la transacción",
            "Aprobado",
            "Costo de la transacción",
            "$0,00",
            "Código CUS",
            "777000222",
            "Número de aprobación",
            "000222",
            "Datos del movimiento",
            "Fecha",
            "19/11/2026 - 7:26 a.m.",
            "Destino del pago",
            "Pagos Rapidos SAS (PagoYa)",
            "Motivo",
            "Universidad Ejemplo de Colombia",
            "Dirección IP",
            "10.0.0.25",
            "Referencias",
            "Referencia 1",
            "02",
            "Referencia 2",
            "800000004",
            "Referencia 3",
            "0001",
            "© Banco Dos S.A. todos los derechos reservados - 2026 VIGIL ADO ВИРЕЛИ ЕЙ ПИСАЛА",
        ]);

        Assert.Equal(new Money(468_900, Currency.COP), result.Total);
        Assert.True(result.TotalConfirmed);
        Assert.Equal(new DateTime(2026, 11, 19, 7, 26, 0), Date(result));
        Assert.StartsWith("Pagos Rapidos", result.Merchant);
        Assert.Equal("Universidad Ejemplo de Colombia", result.Description);
    }

    [Fact]
    public void Gateway_screenshot_saved_as_pdf_never_proposes_status_or_customer_name()
    {
        var result = Parse(
        [
            "Pago Pendiente",
            "Fecha de Transaccion: 19/11/2026 - 07:25 AM",
            "Total COP 468.900,00",
            "No. de Autorizacion F0000000001",
            "No. de Factura 10203040261101",
            "Nombre RUIZ MORA",
            "CARLOS ANDRES",
            "Documento 10203040",
            "Medio de pago",
            "Descargar",
            "Ir al inicio",
        ]);

        Assert.Equal(new Money(468_900, Currency.COP), result.Total);
        Assert.False(result.TotalConfirmed); // "Total" a secas no confirma, igual que en un recibo de tienda
        Assert.Equal(new DateTime(2026, 11, 19, 7, 25, 0), Date(result));
        Assert.True(result.HasTime);
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Pendiente", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Ruiz", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(result.MerchantCandidates, m => m.Contains("Carlos", StringComparison.OrdinalIgnoreCase));
    }
}
