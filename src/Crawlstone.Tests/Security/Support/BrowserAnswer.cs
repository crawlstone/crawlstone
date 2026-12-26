namespace Crawlstone.Tests.Security.Support;

// What a TestBrowser got; Location is empty without a redirect
public sealed record BrowserAnswer(int StatusCode, string Location, string Body);
