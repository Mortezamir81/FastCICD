namespace FastCICD;

public static class DeployerHttpClient
{
	public static HttpClient Create(Func<string> secretKeyProvider, Uri baseAddress)
	{
		var handler = new HmacDelegatingHandler(secretKeyProvider, new HttpClientHandler());
		return new HttpClient(handler)
		{
			BaseAddress = baseAddress,
			Timeout = TimeSpan.FromMinutes(60)
		};
	}

	// HttpClient.BaseAddress cannot be reassigned after the first request, even to the same URI.
	public static HttpClient RefreshEndpoint(HttpClient current, Uri endpoint, Func<Uri, HttpClient> createClient)
	{
		if (string.Equals(current.BaseAddress?.AbsoluteUri, endpoint.AbsoluteUri, StringComparison.Ordinal))
			return current;

		var replacement = createClient(endpoint);
		current.Dispose();
		return replacement;
	}
}
