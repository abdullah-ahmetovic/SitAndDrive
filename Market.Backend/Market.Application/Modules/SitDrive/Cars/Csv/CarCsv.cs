using System.Globalization;
using System.Text;

namespace Market.Application.Modules.SitDrive.Cars.Csv;

/// <summary>
/// The CSV format for car import and export. It follows the Bosnian regional settings, like Excel
/// on a Bosnian Windows: ";" between fields and "," as the decimal sign (85,50).
/// </summary>
public static class CarCsv
{
    public const char Separator = ';';

    /// <summary>At most this many cars in one import file.</summary>
    public const int MaxRows = 500;

    /// <summary>At most 1 MB, which is far more than 500 rows need.</summary>
    public const long MaxFileBytes = 1024 * 1024;

    public static readonly string[] Header =
    [
        "Tablica", "VIN", "Proizvođač", "Model", "Poslovnica", "Boja", "Godina",
        "Mjenjač", "Snaga (kW)", "Potrošnja (L/100 km)", "Cijena/dan (KM)", "Status"
    ];

    /// <summary>The standard Bosnian culture data, not the server's own Windows settings.</summary>
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("bs-Latn-BA");

    public static string TransmissionText(CarTransmission value) =>
        value == CarTransmission.Automatic ? "Automatik" : "Manuelni";

    public static string StatusText(EntityStatus value) =>
        value == EntityStatus.Active ? "Aktivan" : "Neaktivan";

    /// <summary>One CSV line; a field with ";" or quotes is put in quotes, with quotes doubled.</summary>
    public static string FormatLine(IEnumerable<string> fields) =>
        string.Join(Separator, fields.Select(Quote));

    /// <summary>Splits one CSV line into fields, honouring quoted fields.</summary>
    public static List<string> ParseLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else current.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == Separator) { fields.Add(current.ToString().Trim()); current.Clear(); }
            else current.Append(c);
        }

        fields.Add(current.ToString().Trim());
        return fields;
    }

    private static string Quote(string field) =>
        field.IndexOfAny([Separator, '"', '\n', '\r']) >= 0 ? "\"" + field.Replace("\"", "\"\"") + "\"" : field;
}
