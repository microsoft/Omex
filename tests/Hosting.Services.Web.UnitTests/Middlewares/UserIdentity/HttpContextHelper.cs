// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.IO;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests
{
	internal class HttpContextHelper
	{
		public static HttpContext GetContextWithIp(string address)
		{
			(HttpContext context, HttpConnectionFeature feature) = CreateHttpContext();
			feature.RemoteIpAddress = IPAddress.Parse(address);
			context.Request.Body.Close();
			return context;
		}

		public static HttpContext GetContextWithEmail(string email)
		{
			(HttpContext context, _) = CreateHttpContext();
			byte[] emailBytes = Encoding.UTF8.GetBytes($"{{\"Email\":\"{email}\"}}");
			context.Request.Body.Write(emailBytes, 0, emailBytes.Length);
			return context;
		}

		public static (HttpContext context, HttpConnectionFeature feature) CreateHttpContext()
		{
			HttpConnectionFeature feature = new();
			DefaultHttpContext context = new();
			context.Features.Set<IHttpConnectionFeature>(feature);
			context.Request.Body = new MemoryStream();
			return (context, feature);
		}
	}
}
