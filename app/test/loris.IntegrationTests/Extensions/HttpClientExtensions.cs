using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Loris.IntegrationTests.Extensions;

public static class HttpClientExtensions
{
    extension(HttpClient client)
    {
        public HttpClient AuthenticateWith(string token)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                JwtBearerDefaults.AuthenticationScheme,
                token
            );

            return client;
        }
    }
}
