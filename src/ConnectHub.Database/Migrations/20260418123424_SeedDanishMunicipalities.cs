using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConnectHub.Database.Migrations;

/// <inheritdoc />
public partial class SeedDanishMunicipalities : Migration
{
    /// <summary>
    /// All 98 Danish municipalities (kommuner) with their official 4-digit
    /// kommunekode. Source: https://danmarksadresser.dk/adressedata/kodelister/kommunekodeliste.
    /// ContactEmail is constructed as info@{ascii-name}.dk — ø→oe, æ→ae, å→aa.
    /// Hyphens are preserved so multi-word names remain legible
    /// (e.g. "Faaborg-Midtfyn" → info@faaborg-midtfyn.dk).
    /// </summary>
    private static readonly (string Code, string Name, string Email)[] Rows =
    {
        ("0101", "København", "info@koebenhavn.dk"),
        ("0147", "Frederiksberg", "info@frederiksberg.dk"),
        ("0151", "Ballerup", "info@ballerup.dk"),
        ("0153", "Brøndby", "info@broendby.dk"),
        ("0155", "Dragør", "info@dragoer.dk"),
        ("0157", "Gentofte", "info@gentofte.dk"),
        ("0159", "Gladsaxe", "info@gladsaxe.dk"),
        ("0161", "Glostrup", "info@glostrup.dk"),
        ("0163", "Herlev", "info@herlev.dk"),
        ("0165", "Albertslund", "info@albertslund.dk"),
        ("0167", "Hvidovre", "info@hvidovre.dk"),
        ("0169", "Høje-Taastrup", "info@hoeje-taastrup.dk"),
        ("0173", "Lyngby-Taarbæk", "info@lyngby-taarbaek.dk"),
        ("0175", "Rødovre", "info@roedovre.dk"),
        ("0183", "Ishøj", "info@ishoej.dk"),
        ("0185", "Tårnby", "info@taarnby.dk"),
        ("0187", "Vallensbæk", "info@vallensbaek.dk"),
        ("0190", "Furesø", "info@furesoe.dk"),
        ("0201", "Allerød", "info@alleroed.dk"),
        ("0210", "Fredensborg", "info@fredensborg.dk"),
        ("0217", "Helsingør", "info@helsingoer.dk"),
        ("0219", "Hillerød", "info@hilleroed.dk"),
        ("0223", "Hørsholm", "info@hoersholm.dk"),
        ("0230", "Rudersdal", "info@rudersdal.dk"),
        ("0240", "Egedal", "info@egedal.dk"),
        ("0250", "Frederikssund", "info@frederikssund.dk"),
        ("0253", "Greve", "info@greve.dk"),
        ("0259", "Køge", "info@koege.dk"),
        ("0260", "Halsnæs", "info@halsnaes.dk"),
        ("0265", "Roskilde", "info@roskilde.dk"),
        ("0269", "Solrød", "info@solroed.dk"),
        ("0270", "Gribskov", "info@gribskov.dk"),
        ("0306", "Odsherred", "info@odsherred.dk"),
        ("0316", "Holbæk", "info@holbaek.dk"),
        ("0320", "Faxe", "info@faxe.dk"),
        ("0326", "Kalundborg", "info@kalundborg.dk"),
        ("0329", "Ringsted", "info@ringsted.dk"),
        ("0330", "Slagelse", "info@slagelse.dk"),
        ("0336", "Stevns", "info@stevns.dk"),
        ("0340", "Sorø", "info@soroe.dk"),
        ("0350", "Lejre", "info@lejre.dk"),
        ("0360", "Lolland", "info@lolland.dk"),
        ("0370", "Næstved", "info@naestved.dk"),
        ("0376", "Guldborgsund", "info@guldborgsund.dk"),
        ("0390", "Vordingborg", "info@vordingborg.dk"),
        ("0400", "Bornholm", "info@bornholm.dk"),
        ("0410", "Middelfart", "info@middelfart.dk"),
        ("0411", "Christiansø", "info@christiansoe.dk"),
        ("0420", "Assens", "info@assens.dk"),
        ("0430", "Faaborg-Midtfyn", "info@faaborg-midtfyn.dk"),
        ("0440", "Kerteminde", "info@kerteminde.dk"),
        ("0450", "Nyborg", "info@nyborg.dk"),
        ("0461", "Odense", "info@odense.dk"),
        ("0479", "Svendborg", "info@svendborg.dk"),
        ("0480", "Nordfyns", "info@nordfyns.dk"),
        ("0482", "Langeland", "info@langeland.dk"),
        ("0492", "Ærø", "info@aeroe.dk"),
        ("0510", "Haderslev", "info@haderslev.dk"),
        ("0530", "Billund", "info@billund.dk"),
        ("0540", "Sønderborg", "info@soenderborg.dk"),
        ("0550", "Tønder", "info@toender.dk"),
        ("0561", "Esbjerg", "info@esbjerg.dk"),
        ("0563", "Fanø", "info@fanoe.dk"),
        ("0573", "Varde", "info@varde.dk"),
        ("0575", "Vejen", "info@vejen.dk"),
        ("0580", "Aabenraa", "info@aabenraa.dk"),
        ("0607", "Fredericia", "info@fredericia.dk"),
        ("0615", "Horsens", "info@horsens.dk"),
        ("0621", "Kolding", "info@kolding.dk"),
        ("0630", "Vejle", "info@vejle.dk"),
        ("0657", "Herning", "info@herning.dk"),
        ("0661", "Holstebro", "info@holstebro.dk"),
        ("0665", "Lemvig", "info@lemvig.dk"),
        ("0671", "Struer", "info@struer.dk"),
        ("0706", "Syddjurs", "info@syddjurs.dk"),
        ("0707", "Norddjurs", "info@norddjurs.dk"),
        ("0710", "Favrskov", "info@favrskov.dk"),
        ("0727", "Odder", "info@odder.dk"),
        ("0730", "Randers", "info@randers.dk"),
        ("0740", "Silkeborg", "info@silkeborg.dk"),
        ("0741", "Samsø", "info@samsoe.dk"),
        ("0746", "Skanderborg", "info@skanderborg.dk"),
        ("0751", "Aarhus", "info@aarhus.dk"),
        ("0756", "Ikast-Brande", "info@ikast-brande.dk"),
        ("0760", "Ringkøbing-Skjern", "info@ringkoebing-skjern.dk"),
        ("0766", "Hedensted", "info@hedensted.dk"),
        ("0773", "Morsø", "info@morsoe.dk"),
        ("0779", "Skive", "info@skive.dk"),
        ("0787", "Thisted", "info@thisted.dk"),
        ("0791", "Viborg", "info@viborg.dk"),
        ("0810", "Brønderslev", "info@broenderslev.dk"),
        ("0813", "Frederikshavn", "info@frederikshavn.dk"),
        ("0820", "Vesthimmerlands", "info@vesthimmerlands.dk"),
        ("0825", "Læsø", "info@laesoe.dk"),
        ("0840", "Rebild", "info@rebild.dk"),
        ("0846", "Mariagerfjord", "info@mariagerfjord.dk"),
        ("0849", "Jammerbugt", "info@jammerbugt.dk"),
        ("0851", "Aalborg", "info@aalborg.dk"),
        ("0860", "Hjørring", "info@hjoerring.dk"),
    };

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        var now = DateTimeOffset.UtcNow.ToString("O");

        // Skip rows that already exist (Code is the unique key). Keeps the
        // migration safe to run on a database that was pre-seeded by the
        // development DatabaseSeeder.
        foreach (var (code, name, email) in Rows)
        {
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM [Municipalities] WHERE [Code] = '{code}')
                INSERT INTO [Municipalities] ([Id], [Name], [Code], [ContactEmail], [IsActive], [CreatedAt], [UpdatedAt])
                VALUES (NEWID(), N'{name.Replace("'", "''")}', '{code}', '{email}', 1, '{now}', NULL);");
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        var codes = string.Join(",", Rows.Select(r => $"'{r.Code}'"));
        migrationBuilder.Sql($"DELETE FROM [Municipalities] WHERE [Code] IN ({codes});");
    }
}
