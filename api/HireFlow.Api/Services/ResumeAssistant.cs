using System.Net.Http.Headers;
using System.Text.Json;
using HireFlow.Api.Dtos;
using Microsoft.Extensions.Options;

namespace HireFlow.Api.Services;

public class OpenAiOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
    public string BaseUrl { get; set; } = "";
}

public class ResumeAssistant(HttpClient http, IOptions<OpenAiOptions> options)
{
    private const string Instructions =
        "You improve one section of a CV. Rewrite the text so it is clear, concise and uses strong action verbs. " +
        "Never invent employers, dates, numbers, qualifications or skills that are not in the text. " +
        "Reply with the rewritten text only.";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ApiKey);

    public async Task<string> Suggest(AssistRequest request, CancellationToken cancellation)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "responses")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ApiKey) },
            Content = JsonContent.Create(new
            {
                model = options.Value.Model,
                instructions = Instructions,
                input = $"Section: {request.Section}\nJob title: {request.JobTitle}\nText:\n{request.Text}",
                reasoning = new { effort = "none" },
                max_output_tokens = 800,
                store = false,
            }),
        };
        using var response = await http.SendAsync(message, cancellation);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);

        // The output can hold other item types besides the message, so it is filtered rather than indexed.
        var parts = body.GetProperty("output").EnumerateArray()
            .Where(item => item.GetProperty("type").ValueEquals("message"))
            .SelectMany(item => item.GetProperty("content").EnumerateArray())
            .Where(part => part.GetProperty("type").ValueEquals("output_text"))
            .Select(part => part.GetProperty("text").GetString());
        return string.Concat(parts).Trim();
    }
}
