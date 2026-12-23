using System.Net;
using System.Net.Http.Json;
using System.Text;
using ClientHub.Contracts;

namespace ClientHub.Api.Tests;

public class ImportTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string Header = "FirstName,LastName,Email,Phone,BirthDate,Address\n";

    private static Task<HttpResponseMessage> Post(HttpClient client, string path, byte[] content) =>
        client.PostAsync(path, new MultipartFormDataContent { { new ByteArrayContent(content), "file", "clients.csv" } });

    private async Task<ImportReport> Preview(string content) => await Preview(Encoding.UTF8.GetBytes(content));

    private async Task<ImportReport> Preview(byte[] content)
    {
        var response = await Post(api.Admin, "/clients/import/preview", content);
        await response.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<ImportReport>())!;
    }

    private async Task<int> CountMatching(string search) =>
        (await api.Agent.GetFromJsonAsync<Page<ClientSummary>>($"/clients?search={search}"))!.TotalItems;

    [Fact]
    public async Task Preview_saves_nothing_and_import_saves_everything()
    {
        const string file = Header + """
            José,Importado,jose@import.dev,,1990-01-31,"Rua A, 10"

            Ana,Importado,ana@import.dev,+55 11 91234-5678,1985-12-01,"Said ""hi"" street"
            """;

        var preview = await Preview(file);
        Assert.Equal((2, 2, 0, false), (preview.TotalRows, preview.ValidRows, preview.ErrorCount, preview.Imported));
        Assert.Equal("José Importado", preview.Sample[0].FullName);
        Assert.Equal(0, await CountMatching("importado"));

        var response = await Post(api.Admin, "/clients/import", Encoding.UTF8.GetBytes(file));
        await response.ShouldBe(HttpStatusCode.OK);
        Assert.True((await response.Content.ReadFromJsonAsync<ImportReport>())!.Imported);
        Assert.Equal(2, await CountMatching("importado"));

        var id = (await api.Agent.GetFromJsonAsync<Page<ClientSummary>>("/clients?search=jose@import"))!.Items[0].Id;
        var client = await api.Agent.GetClientAsync(id);
        Assert.Equal(("Rua A, 10", ClientStatus.Lead), (client.Address, client.Status));
    }

    [Fact]
    public async Task One_bad_row_stops_the_whole_import()
    {
        const string file = Header + """
            Good,Row,good@atomic.dev,,1990-01-31,Rua A
            B4d,Row,bad@atomic.dev,,31/01/1990,Rua A
            """;

        var response = await Post(api.Admin, "/clients/import", Encoding.UTF8.GetBytes(file));

        await response.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var report = (await response.Content.ReadFromJsonAsync<ImportReport>())!;
        Assert.Equal([(3, "FirstName"), (3, "BirthDate")], report.Errors.Select(e => (e.Line, e.Field!)));
        Assert.Contains("YYYY-MM-DD", report.Errors[1].Message);
        Assert.Equal(0, await CountMatching("atomic.dev"));
    }

    [Fact]
    public async Task Repeated_emails_are_errors_in_the_file_and_against_the_database()
    {
        await api.Agent.CreateClientAsync(ApiExtensions.NewClient("taken@repeat.dev"));

        var report = await Preview(Header + """
            Ana,A,twice@repeat.dev,,1990-01-31,Rua A
            Ana,B,TWICE@repeat.dev,,1990-01-31,Rua A
            Ana,C,taken@repeat.dev,,1990-01-31,Rua A
            """);

        Assert.Equal([3, 4], report.Errors.Select(e => e.Line));
        Assert.Contains("line 2", report.Errors[0].Message);
        Assert.Equal(1, report.ValidRows);
    }

    [Fact]
    public async Task Accepts_semicolons_any_column_order_and_a_byte_order_mark()
    {
        var report = await Preview("\uFEFFemail;firstname;lastname;birthdate;address;phone\r\nana@semi.dev;Ana;Lima;1990-01-31;Rua A, 10;\r\n");

        Assert.Equal((1, 0), (report.ValidRows, report.ErrorCount));
    }

    [Theory]
    [InlineData("", "empty")]
    [InlineData("José;Silva;24;Rua A", "Missing")]
    [InlineData(Header, "no clients")]
    [InlineData(Header + "Ana,Lima,a@x.dev,,1990-01-31,Rua A, 10", "Expected 6 columns but found 7")]
    [InlineData(Header + "Ana,Lima,a@x.dev,,1990-01-31,Rua \"A\" 10", "quotes")]
    public async Task Explains_unusable_files(string content, string expected) =>
        Assert.Contains(expected, Assert.Single((await Preview(content)).Errors).Message);

    [Fact]
    public async Task Explains_files_in_the_wrong_encoding() =>
        Assert.Contains("UTF-8", Assert.Single((await Preview(Encoding.Latin1.GetBytes(Header + "José,Silva,j@x.dev,,1990-01-31,Rua A"))).Errors).Message);

    [Fact]
    public async Task Refuses_more_than_5000_rows()
    {
        var rows = Enumerable.Range(0, 5001).Select(i => $"Ana,Lima,a{i}@x.dev,,1990-01-31,Rua A");

        Assert.Contains("5000", Assert.Single((await Preview(Header + string.Join('\n', rows))).Errors).Message);
    }

    [Fact]
    public async Task Only_admins_import() =>
        await (await Post(api.Agent, "/clients/import", Encoding.UTF8.GetBytes(Header))).ShouldBe(HttpStatusCode.Forbidden);
}
