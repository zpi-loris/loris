using System.Net.Http.Headers;
using Loris.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace loris.IntegrationTests.Extensions;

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
