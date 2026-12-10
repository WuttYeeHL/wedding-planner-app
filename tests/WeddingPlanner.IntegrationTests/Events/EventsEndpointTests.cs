using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using WeddingPlanner.Application.Events;
using WeddingPlanner.Application.Weddings;
using WeddingPlanner.IntegrationTests.Fixtures;

namespace WeddingPlanner.IntegrationTests.Events;

public class EventsEndpointTests(WeddingPlannerApiFactory factory)
{
    // Same JSON settings as the API: camelCase names and enums as strings.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly CreateEventRequest Ceremony =
        new("Ceremony", new DateOnly(2027, 11, 20), new TimeOnly(15, 30), "Kumeu Valley Estate", "1 Vineyard Road, Kumeu");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---- Create ----

    [Fact]
    public async Task Create_returns_201_with_the_event_and_its_location()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);

        var response = await client.PostAsJsonAsync(EventsUrl(weddingId), Ceremony, Json, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<EventResponse>(Json, Ct))!;
        created.WeddingId.Should().Be(weddingId);
        created.Name.Should().Be("Ceremony");
        created.Date.Should().Be(new DateOnly(2027, 11, 20));
        created.StartTime.Should().Be(new TimeOnly(15, 30));
        created.VenueName.Should().Be("Kumeu Valley Estate");
        created.VenueAddress.Should().Be("1 Vineyard Road, Kumeu");
        response.Headers.Location!.AbsolutePath.Should().BeEquivalentTo($"{EventsUrl(weddingId)}/{created.Id}");
    }

    [Fact]
    public async Task Created_event_can_be_fetched_from_its_location()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var createResponse = await client.PostAsJsonAsync(EventsUrl(weddingId), Ceremony, Json, Ct);
        var created = await createResponse.Content.ReadFromJsonAsync<EventResponse>(Json, Ct);

        var response = await client.GetAsync(createResponse.Headers.Location, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await response.Content.ReadFromJsonAsync<EventResponse>(Json, Ct);
        fetched.Should().Be(created);
    }

    [Fact]
    public async Task Response_json_has_the_date_time_and_utc_formats_the_frontend_expects()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var createResponse = await client.PostAsJsonAsync(EventsUrl(weddingId), Ceremony, Json, Ct);

        // Fetched (not the create response) so the values have been through the database.
        var response = await client.GetAsync(createResponse.Headers.Location, Ct);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));

        json.RootElement.GetProperty("date").GetString().Should().Be("2027-11-20");
        json.RootElement.GetProperty("startTime").GetString().Should().Be("15:30:00");
        json.RootElement.GetProperty("createdAtUtc").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task Create_with_invalid_input_returns_400_with_camel_case_field_errors()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var request = Ceremony with { Name = "", VenueName = new string('a', 201) };

        var response = await client.PostAsJsonAsync(EventsUrl(weddingId), request, Json, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var errors = json.RootElement.GetProperty("errors");
        errors.TryGetProperty("name", out _).Should().BeTrue();
        errors.TryGetProperty("venueName", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Create_in_another_users_wedding_returns_404_and_creates_nothing()
    {
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(ownerClient);

        var response = await otherClient.PostAsJsonAsync(EventsUrl(weddingId), Ceremony, Json, Ct);

        await ShouldBeNotFoundAsync(response, "Wedding.NotFound");
        var ownersList = await ListAsync(ownerClient, weddingId);
        ownersList.Should().BeEmpty();
    }

    // ---- List ----

    [Fact]
    public async Task List_returns_the_weddings_events_in_running_order()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var otherWeddingId = await CreateWeddingAsync(client);
        await CreateEventAsync(client, weddingId, Ceremony with { Name = "Reception", StartTime = new TimeOnly(18, 0) });
        await CreateEventAsync(client, weddingId, Ceremony with { Name = "Tea ceremony", Date = null, StartTime = null });
        await CreateEventAsync(client, weddingId, Ceremony);
        await CreateEventAsync(client, otherWeddingId, Ceremony with { Name = "Other wedding's event" });

        var response = await client.GetAsync(EventsUrl(weddingId), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<EventResponse>>(Json, Ct);
        list!.Select(e => e.Name).Should().Equal("Ceremony", "Reception", "Tea ceremony");
    }

    [Fact]
    public async Task List_for_another_users_wedding_returns_404()
    {
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(ownerClient);
        await CreateEventAsync(ownerClient, weddingId, Ceremony);

        var response = await otherClient.GetAsync(EventsUrl(weddingId), Ct);

        await ShouldBeNotFoundAsync(response, "Wedding.NotFound");
    }

    // ---- Get ----

    [Fact]
    public async Task Get_another_users_event_returns_404()
    {
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(ownerClient);
        var created = await CreateEventAsync(ownerClient, weddingId, Ceremony);

        var response = await otherClient.GetAsync(EventUrl(weddingId, created.Id), Ct);

        await ShouldBeNotFoundAsync(response, "Event.NotFound");
    }

    [Fact]
    public async Task Get_an_event_through_another_wedding_returns_404()
    {
        // The user is a member of both weddings, but the event is not in the wedding named in the URL.
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var otherWeddingId = await CreateWeddingAsync(client);
        var created = await CreateEventAsync(client, otherWeddingId, Ceremony);

        var response = await client.GetAsync(EventUrl(weddingId, created.Id), Ct);

        await ShouldBeNotFoundAsync(response, "Event.NotFound");
    }

    [Fact]
    public async Task Get_an_event_that_does_not_exist_returns_404()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);

        var response = await client.GetAsync(EventUrl(weddingId, Guid.NewGuid()), Ct);

        await ShouldBeNotFoundAsync(response, "Event.NotFound");
    }

    // ---- Update ----

    [Fact]
    public async Task Update_returns_200_with_the_new_details_and_saves_them()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var created = await CreateEventAsync(client, weddingId, Ceremony);
        var update = new UpdateEventRequest("Reception", new DateOnly(2027, 11, 21), new TimeOnly(18, 0), "The Hall", null);

        var response = await client.PutAsJsonAsync(EventUrl(weddingId, created.Id), update, Json, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var expected = created with
        {
            Name = "Reception",
            Date = new DateOnly(2027, 11, 21),
            StartTime = new TimeOnly(18, 0),
            VenueName = "The Hall",
            VenueAddress = null,
        };
        var updated = await response.Content.ReadFromJsonAsync<EventResponse>(Json, Ct);
        updated.Should().Be(expected);
        var fetched = await client.GetFromJsonAsync<EventResponse>(EventUrl(weddingId, created.Id), Json, Ct);
        fetched.Should().Be(expected);
    }

    [Fact]
    public async Task Update_with_invalid_input_returns_400()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var created = await CreateEventAsync(client, weddingId, Ceremony);

        var response = await client.PutAsJsonAsync(
            EventUrl(weddingId, created.Id), new UpdateEventRequest("", null, null, null, null), Json, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_another_users_event_returns_404_and_changes_nothing()
    {
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(ownerClient);
        var created = await CreateEventAsync(ownerClient, weddingId, Ceremony);

        var response = await otherClient.PutAsJsonAsync(
            EventUrl(weddingId, created.Id), new UpdateEventRequest("Hijacked", null, null, null, null), Json, Ct);

        await ShouldBeNotFoundAsync(response, "Event.NotFound");
        var fetched = await ownerClient.GetFromJsonAsync<EventResponse>(EventUrl(weddingId, created.Id), Json, Ct);
        fetched!.Name.Should().Be("Ceremony");
    }

    // ---- Delete ----

    [Fact]
    public async Task Delete_returns_204_and_the_event_is_gone()
    {
        var client = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(client);
        var created = await CreateEventAsync(client, weddingId, Ceremony);

        var response = await client.DeleteAsync(EventUrl(weddingId, created.Id), Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var getResponse = await client.GetAsync(EventUrl(weddingId, created.Id), Ct);
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_another_users_event_returns_404_and_keeps_it()
    {
        var ownerClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var otherClient = await TestUsers.CreateSignedInClientAsync(factory, Ct);
        var weddingId = await CreateWeddingAsync(ownerClient);
        var created = await CreateEventAsync(ownerClient, weddingId, Ceremony);

        var response = await otherClient.DeleteAsync(EventUrl(weddingId, created.Id), Ct);

        await ShouldBeNotFoundAsync(response, "Event.NotFound");
        var getResponse = await ownerClient.GetAsync(EventUrl(weddingId, created.Id), Ct);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ---- Authentication ----

    [Theory]
    [InlineData("GET", false)]
    [InlineData("POST", false)]
    [InlineData("GET", true)]
    [InlineData("PUT", true)]
    [InlineData("DELETE", true)]
    public async Task Requests_without_a_token_return_401(string method, bool forOneEvent)
    {
        var client = factory.CreateClient();
        var weddingId = Guid.NewGuid();
        var url = forOneEvent ? EventUrl(weddingId, Guid.NewGuid()) : EventsUrl(weddingId);
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(Ceremony, options: Json);
        }

        var response = await client.SendAsync(request, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string EventsUrl(Guid weddingId) => $"/api/weddings/{weddingId}/events";

    private static string EventUrl(Guid weddingId, Guid eventId) => $"{EventsUrl(weddingId)}/{eventId}";

    private static async Task<Guid> CreateWeddingAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/weddings", new CreateWeddingRequest("Alex & Sam", null, 10_000m), Json, Ct);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<WeddingResponse>(Json, Ct))!.Id;
    }

    private static async Task<EventResponse> CreateEventAsync(HttpClient client, Guid weddingId, CreateEventRequest request)
    {
        var response = await client.PostAsJsonAsync(EventsUrl(weddingId), request, Json, Ct);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<EventResponse>(Json, Ct))!;
    }

    private static async Task<List<EventResponse>> ListAsync(HttpClient client, Guid weddingId) =>
        (await client.GetFromJsonAsync<List<EventResponse>>(EventsUrl(weddingId), Json, Ct))!;

    private static async Task ShouldBeNotFoundAsync(HttpResponseMessage response, string expectedCode)
    {
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        json.RootElement.GetProperty("code").GetString().Should().Be(expectedCode);
    }
}
