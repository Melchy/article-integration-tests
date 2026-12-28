using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

// Every error is a problem details response, clients rely on it.
public sealed class ErrorResponseTests
{
    [Test]
    [Arguments("/api/lists", "{ }", "Name")]
    [Arguments("/api/lists", "{ \"name\": \" \" }", "Name")]
    [Arguments("/api/tags", "{ }", "Name")]
    [Arguments("/api/tags", "{ \"name\": \"a tag with a name which is longer than fifty characters\" }", "Name")]
    public async Task ValidationErrorNamesTheInvalidProperty(string url, string json, string expectedProperty)
    {
        await using var app = await TestApp.Create();

        var body = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var response = await app.Client.PostAsync(url, body);

        var problem = await ReadProblem(response, HttpStatusCode.BadRequest);
        var invalidProperties = problem.GetProperty("errors").EnumerateObject().Select(p => p.Name);
        Assert.That(invalidProperties, Is.EqualTo(new[] { expectedProperty }).IgnoreCase);
    }

    [Test]
    public async Task ValidationErrorNamesAllInvalidProperties()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PostAsJsonAsync($"/api/items/{item.Id}/comments", new { });

        var problem = await ReadProblem(response, HttpStatusCode.BadRequest);
        var invalidProperties = problem.GetProperty("errors").EnumerateObject().Select(p => p.Name);
        Assert.That(invalidProperties, Is.EquivalentTo(new[] { "Author", "Text" }).IgnoreCase);
    }

    [Test]
    [Arguments("/api/lists/9c1b8a3e-0000-0000-0000-000000000000")]
    [Arguments("/api/items/9c1b8a3e-0000-0000-0000-000000000000")]
    [Arguments("/api/items/9c1b8a3e-0000-0000-0000-000000000000/comments")]
    public async Task NotFoundIsProblemDetails(string url)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.GetAsync(url);

        await ReadProblem(response, HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments("/api/lists")]
    [Arguments("/api/tags")]
    public async Task ConflictSaysWhatAlreadyExists(string url)
    {
        await using var app = await TestApp.Create();
        await app.Client.PostAsJsonAsync(url, new { name = "home" });

        var response = await app.Client.PostAsJsonAsync(url, new { name = "home" });

        var problem = await ReadProblem(response, HttpStatusCode.Conflict);
        Assert.That(problem.GetProperty("detail").GetString(), Does.Contain("'home' already exists"));
    }

    [Test]
    [Arguments("PATCH", "/api/lists")]
    [Arguments("DELETE", "/api/items")]
    [Arguments("PUT", "/api/tags")]
    public async Task UnsupportedMethodIsRefused(string method, string url)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.MethodNotAllowed));
    }

    private static async Task<JsonElement> ReadProblem(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
        Assert.That(response.Content.Headers.ContentType!.MediaType, Is.EqualTo("application/problem+json"));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(problem.GetProperty("status").GetInt32(), Is.EqualTo((int)expectedStatus));
        return problem;
    }
}
