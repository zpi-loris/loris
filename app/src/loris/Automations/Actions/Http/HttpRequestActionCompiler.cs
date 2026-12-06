using System.Net.Http.Headers;
using System.Text.Json;
using Loris.Results;
using Loris.Results.Errors;
using static System.Net.Mime.MediaTypeNames;

namespace Loris.Automations.Actions.Example;

public class HttpRequestActionCompiler(IHttpClientFactory clientFactory)
    : ActionCompilerBase<HttpRequestActionDto>
{
    private readonly IHttpClientFactory _clientFactory = clientFactory;

    public const string REQUEST_MESSAGE = "HttpRequestMessage";

    protected override async Task<BlockValidationResult> ValidateAsync(
        HttpRequestActionDto dto,
        CancellationToken cancellationToken
    )
    {
        var errors = new List<BlockError>();

        if (
            !(
                dto.Get is not null
                ^ dto.Post is not null
                ^ dto.Put is not null
                ^ dto.Delete is not null
                ^ dto.Patch is not null
            )
        )
        {
            errors.Add(
                new BlockError(
                    "",
                    "",
                    $"You need to choose one of the methods {string.Join(
                            ",",
                            nameof(dto.Get),
                            nameof(dto.Post),
                            nameof(dto.Put),
                            nameof(dto.Delete),
                            nameof(dto.Patch)
                            )} for a request action."
                )
            );
        }

        if (dto.Json is not null && dto.Text is not null)
        {
            errors.Add(
                new BlockError(
                    "",
                    "",
                    $"You can use only one of the body types {nameof(dto.Json)} or {nameof(dto.Text)} for a request action."
                )
            );
        }

        if (dto.Json is not null && !ValidateJson(dto.Json))
        {
            errors.Add(
                new BlockError(nameof(dto.Json), dto.Json, $"JSON string value is not a valid json")
            );
        }

        var httpRequestMessage = new HttpRequestMessage();
        TryToAddHeaders(dto, errors, httpRequestMessage);

        if (errors.Count > 0)
        {
            return errors;
        }

        if (dto.Get is not null)
        {
            httpRequestMessage.Method = HttpMethod.Get;
            httpRequestMessage.RequestUri = new Uri(dto.Get);
        }
        else if (dto.Post is not null)
        {
            httpRequestMessage.Method = HttpMethod.Post;
            httpRequestMessage.RequestUri = new Uri(dto.Post);
            AddBodyIfExists(dto, httpRequestMessage);
        }
        else if (dto.Put is not null)
        {
            httpRequestMessage.Method = HttpMethod.Put;
            httpRequestMessage.RequestUri = new Uri(dto.Put);
            AddBodyIfExists(dto, httpRequestMessage);
        }
        else if (dto.Delete is not null)
        {
            httpRequestMessage.Method = HttpMethod.Delete;
            httpRequestMessage.RequestUri = new Uri(dto.Delete);
        }
        else if (dto.Patch is not null)
        {
            httpRequestMessage.Method = HttpMethod.Patch;
            httpRequestMessage.RequestUri = new Uri(dto.Patch);
            AddBodyIfExists(dto, httpRequestMessage);
        }

        return new Dictionary<string, object> { { REQUEST_MESSAGE, httpRequestMessage } };
    }

    protected override ActionDelegate Compile(HttpRequestActionDto dto, LookupContext? lookup)
    {
        var httpRequestMessage = lookup!.Get<HttpRequestMessage>(REQUEST_MESSAGE);
        return CompileHttpRequest(httpRequestMessage, _clientFactory);
    }

    private static ActionDelegate CompileHttpRequest(
        HttpRequestMessage request,
        IHttpClientFactory factory
    ) =>
        async (token) =>
        {
            var client = factory.CreateClient();
            var response = await client.SendAsync(request, token);
            if (!response.IsSuccessStatusCode)
            {
                return Result.Failure(
                    ActionErrors.HttpRequestFailed(response.Content.ToString() ?? "Unknown")
                );
            }
            return Result.Success();
        };

    private static void TryToAddHeaders(
        HttpRequestActionDto dto,
        List<BlockError> errors,
        HttpRequestMessage httpRequestMessage
    )
    {
        foreach (var header in dto.Headers ?? [])
        {
            if (header.Header.Trim() == "")
            {
                errors.Add(
                    new BlockError(
                        nameof(dto.Headers),
                        header.ToString(),
                        "The header name cannot be empty"
                    )
                );
                continue;
            }
            if (header.Value.Any(@char => !char.IsAscii(@char)))
            {
                errors.Add(
                    new BlockError(
                        nameof(dto.Headers),
                        header.ToString(),
                        "The header value can contain only ASCII characters unfortunately (Polish discrimination bro)"
                    )
                );
                continue;
            }
            try
            {
                httpRequestMessage.Headers.Add(header.Header, header.Value);
            }
            catch (InvalidOperationException)
            {
                errors.Add(
                    new BlockError(
                        nameof(dto.Headers),
                        header.ToString(),
                        "Misused header name. You can only use request headers, not response/content headers."
                    )
                );
            }
            catch (FormatException)
            {
                errors.Add(
                    new BlockError(
                        nameof(dto.Headers),
                        header.ToString(),
                        "The header name format is invalid OR the header value format is invalid for this header name"
                    )
                );
            }
        }
    }

    private static void AddBodyIfExists(
        HttpRequestActionDto dto,
        HttpRequestMessage httpRequestMessage
    )
    {
        if (dto.Json is not null)
        {
            httpRequestMessage.Content = new StringContent(
                dto.Json,
                System.Text.Encoding.UTF8,
                Application.Json
            );
        }
        else if (dto.Text is not null)
        {
            httpRequestMessage.Content = new StringContent(dto.Text, System.Text.Encoding.UTF8);
        }
    }

    private static bool ValidateJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
