using SQLite;

namespace PiRadar.Data.Migrations;

/// <summary>
/// Sin cambios de esquema: solo sube la versión. Desde aquí los movimientos y las tasas pueden tener EUR, GBP, AUD,
/// CNY, JPY e ILS. Una app 1.6 (esquema 2) cargaría un respaldo con esas monedas, ya habría reemplazado su BD y
/// después fallaría al leerlo; con el esquema 3 rechaza el respaldo antes de tocar nada.
/// </summary>
internal sealed class Migration003_MoreCurrencies : IMigration
{
    public int Version => 3;

    public void Apply(SQLiteConnection db)
    {
    }
}
