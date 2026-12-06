namespace Loris.IntegrationTests.Controllers;

[Collection(LorisApplicationFactory.CollectionKey)]
public class AutomationsControllerTests(LorisApplicationFactory timescaleDbApplicationFactory)
{
    private readonly LorisApplicationFactory _appFactory = timescaleDbApplicationFactory;

    [Fact]
    public void Test1()
    {
        Assert.True(true);
    }
}
