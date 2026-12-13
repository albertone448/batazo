using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminTeamCrestEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "crest_admin@example.com", "crest_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "crest_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Admin_can_upload_serve_with_etag_and_delete_team_crest_and_invalid_files_are_rejected()
    {
        using var adminClient = await CreateAdminClientAsync();

        var team = (await (await adminClient.PostAsJsonAsync("/api/admin/teams", new SaveTeamRequest
        {
            Name = "Herediano",
            Code = "HER",
            Color = "#FACC15",
        })).Content.ReadFromJsonAsync<TeamResponse>())!;

        // Minimal valid PNG header bytes
        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

        // 1. Invalid format (plain text) -> 400
        using (var badContent = CreateMultipartFile("fake.png", "not-a-png"u8.ToArray(), "image/png"))
        {
            var badRes = await adminClient.PostAsync($"/api/admin/teams/{team.Id}/crest", badContent);
            Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);
        }

        // 2. Oversized (> 200 KB) -> 400
        var hugePng = new byte[TeamCrest.MaxSizeBytes + 10];
        Array.Copy(validPng, hugePng, validPng.Length);
        using (var hugeContent = CreateMultipartFile("huge.png", hugePng, "image/png"))
        {
            var hugeRes = await adminClient.PostAsync($"/api/admin/teams/{team.Id}/crest", hugeContent);
            Assert.Equal(HttpStatusCode.BadRequest, hugeRes.StatusCode);
        }

        // 3. Valid PNG -> 200 with cache-busted crestUrl
        string crestUrl;
        using (var okContent = CreateMultipartFile("her.png", validPng, "image/png"))
        {
            var okRes = await adminClient.PostAsync($"/api/admin/teams/{team.Id}/crest", okContent);
            Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
            var body = (await okRes.Content.ReadFromJsonAsync<UploadTeamCrestResponse>())!;
            crestUrl = body.CrestUrl;
            Assert.StartsWith($"/api/teams/{team.Id}/crest?v=", crestUrl);
        }

        // 4. GET crest returns 200, image/png, ETag and Cache-Control
        var getRes = await adminClient.GetAsync(crestUrl);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        Assert.Equal("image/png", getRes.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(getRes.Headers.ETag);
        Assert.NotNull(getRes.Headers.CacheControl);
        Assert.Equal(validPng, await getRes.Content.ReadAsByteArrayAsync());

        // 5. Conditional GET with matching ETag returns 304 NotModified
        using var condReq = new HttpRequestMessage(HttpMethod.Get, crestUrl);
        condReq.Headers.IfNoneMatch.Add(getRes.Headers.ETag);
        var notModifiedRes = await adminClient.SendAsync(condReq);
        Assert.Equal(HttpStatusCode.NotModified, notModifiedRes.StatusCode);

        // 6. DELETE crest removes it and subsequent GET returns 404
        Assert.Equal(HttpStatusCode.NoContent, (await adminClient.DeleteAsync($"/api/admin/teams/{team.Id}/crest")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.GetAsync(crestUrl)).StatusCode);
    }

    private static MultipartFormDataContent CreateMultipartFile(string fileName, byte[] bytes, string contentType)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }
}
