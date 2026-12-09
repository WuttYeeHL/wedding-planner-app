using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Weddings;

public class WeddingsEndpointTests(WeddingPlannerApiFactory factory)
{
    private const string WeddingsUrl = "/api/weddings";

    // Same JSON settings as the API: camelCase names and enums as strings.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly CreateWeddingRequest ValidRequest = new("Alex & Sam", new DateOnly(2027, 11, 20), 35_000.50m);

    [Fact]
    public async Task Create_returns_201_with_the_wedding_and_its_location()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);

        var response = await client.PostAsJsonAsync(WeddingsUrl, ValidRequest, Json, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<WeddingResponse>(Json, ct))!;
        created.Name.Should().Be("Alex & Sam");
        created.WeddingDate.Should().Be(new DateOnly(2027, 11, 20));
        created.TotalBudget.Should().Be(35_000.50m);
        created.MyRole.Should().Be(WeddingRole.Owner);
        response.Headers.Location!.AbsolutePath.Should().BeEquivalentTo($"{WeddingsUrl}/{created.Id}");
    }

    [Fact]
    public async Task Created_wedding_can_be_fetched_from_its_location()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);
        var createResponse = await client.PostAsJsonAsync(WeddingsUrl, ValidRequest, Json, ct);
        var created = await createResponse.Content.ReadFromJsonAsync<WeddingResponse>(Json, ct);

        var response = await client.GetAsync(createResponse.Headers.Location, ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await response.Content.ReadFromJsonAsync<WeddingResponse>(Json, ct);
        fetched.Should().Be(created);
    }

    [Fact]
    public async Task Response_json_has_the_role_as_text_and_the_time_as_utc()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);
        var createResponse = await client.PostAsJsonAsync(WeddingsUrl, ValidRequest, Json, ct);

        // Fetched (not the create response) so the values have been through the database.
        var response = await client.GetAsync(createResponse.Headers.Location, ct);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));

        json.RootElement.GetProperty("myRole").GetString().Should().Be("Owner");
        json.RootElement.GetProperty("createdAtUtc").GetString().Should().EndWith("Z");
        json.RootElement.GetProperty("weddingDate").GetString().Should().Be("2027-11-20");
    }

    [Fact]
    public async Task Create_with_invalid_input_returns_400_with_camel_case_field_errors()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);

        var response = await client.PostAsJsonAsync(WeddingsUrl, new CreateWeddingRequest("", null, -1m), Json, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var errors = json.RootElement.GetProperty("errors");
        errors.TryGetProperty("name", out _).Should().BeTrue();
        errors.TryGetProperty("totalBudget", out _).Should().BeTrue();
    }

    [Fact]
    public async Task List_returns_only_the_signed_in_users_weddings()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, ct);
        await client.PostAsJsonAsync(WeddingsUrl, ValidRequest with { Name = "Mine" }, Json, ct);
        await otherClient.PostAsJsonAsync(WeddingsUrl, ValidRequest with { Name = "Not mine" }, Json, ct);

        var response = await client.GetAsync(WeddingsUrl, ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<WeddingSummaryResponse>>(Json, ct);
        list.Should().ContainSingle().Which.Name.Should().Be("Mine");
    }

    [Fact]
    public async Task Get_another_users_wedding_returns_404()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, ct);
        var createResponse = await ownerClient.PostAsJsonAsync(WeddingsUrl, ValidRequest, Json, ct);

        var response = await otherClient.GetAsync(createResponse.Headers.Location, ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("code").GetString().Should().Be("Wedding.NotFound");
    }

    [Fact]
    public async Task Get_a_wedding_that_does_not_exist_returns_404()
    {
        var ct = TestContext.Current.CancellationToken;
        var client = await TestUsers.CreateSignedInClientAsync(factory, ct);

        var response = await client.GetAsync($"{WeddingsUrl}/{Guid.NewGuid()}", ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("GET", WeddingsUrl)]
    [InlineData("POST", WeddingsUrl)]
    [InlineData("GET", WeddingsUrl + "/7d3f1a52-0c4e-4b8f-9a61-2f5e8b9c0d13")]
    public async Task Requests_without_a_token_return_401(string method, string url)
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(ValidRequest, options: Json);
        }

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
