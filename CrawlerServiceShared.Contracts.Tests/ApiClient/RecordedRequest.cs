using System;
using System.Net.Http;

namespace CrawlerServiceShared.Contracts.Tests.ApiClient;

//What the fake transport saw of one request; copied at send time, because the client disposes the request afterwards
internal sealed record RecordedRequest(HttpMethod Method, Uri? Uri, string? MediaType, string? Body);
