using Loris.Data;
using Loris.Models;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Loris.IntegrationTests.Controllers;

[Collection(LorisApplicationFactory.CollectionKey)]
public class FunctionsControllerTests(LorisApplicationFactory timescaleDbApplicationFactory)
{
    private readonly LorisApplicationFactory _appFactory = timescaleDbApplicationFactory;

    [Fact]
    public void Test1() { }
}
