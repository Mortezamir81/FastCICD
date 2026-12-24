using System.Net;

namespace FastCICD.Tests;

public class DeployerHttpClientTests
{
	[Theory]
	[InlineData("http://localhost:5182", "http://localhost:5182")]
	[InlineData("http://localhost:5182", "http://LOCALHOST:5182/")]
	[InlineData("http://localhost:5182/deploy/", "http://localhost:5182/deploy/")]
	public async Task RefreshEndpoint_ReusesStartedClient_WhenEndpointIsUnchanged(string initial, string refreshed)
	{
		using var client = new HttpClient(new OkHandler()) { BaseAddress = new Uri(initial) };
		using var firstResponse = await client.GetAsync("api/version?projectName=Test");
		Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

		var created = false;
		var result = DeployerHttpClient.RefreshEndpoint(client, new Uri(refreshed), uri =>
		{
			created = true;
			return new HttpClient(new OkHandler()) { BaseAddress = uri };
		});

		Assert.Same(client, result);
		Assert.False(created);
		using var secondResponse = await result.GetAsync("api/version?projectName=Test");
		Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
	}

	[Theory]
	[InlineData("http://localhost:5182/", "http://localhost:5183/")]
	[InlineData("http://localhost:5182/deploy", "http://localhost:5182/deploy/")]
	[InlineData("http://localhost:5182/", "https://localhost:5182/")]
	public async Task RefreshEndpoint_ReplacesAndDisposesStartedClient_WhenEndpointChanges(string initial, string refreshed)
	{
		var previous = new HttpClient(new OkHandler()) { BaseAddress = new Uri(initial) };
		using var firstResponse = await previous.GetAsync("api/version?projectName=Test");
		Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

		var newUri = new Uri(refreshed);
		using var result = DeployerHttpClient.RefreshEndpoint(previous, newUri, uri =>
			new HttpClient(new OkHandler()) { BaseAddress = uri });

		Assert.NotSame(previous, result);
		Assert.Equal(newUri, result.BaseAddress);
		await Assert.ThrowsAsync<ObjectDisposedException>(() => previous.GetAsync("api/version?projectName=Test"));
		using var secondResponse = await result.GetAsync("api/version?projectName=Test");
		Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
	}

	private sealed class OkHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			=> Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
	}
}
