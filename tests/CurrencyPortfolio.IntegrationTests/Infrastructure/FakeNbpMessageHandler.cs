using System.Net;

namespace CurrencyPortfolio.IntegrationTests.Infrastructure;

public class FakeNbpMessageHandler : HttpMessageHandler
{
    private Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

    public FakeNbpMessageHandler()
    {
        _responseFactory = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    public void SetupResponse(string jsonContent, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        _responseFactory = _ => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json")
        };
    }

    public void SetupError()
    {
        _responseFactory = _ => throw new HttpRequestException("Simulated NBP API failure");
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(_responseFactory(request));
    }
}
