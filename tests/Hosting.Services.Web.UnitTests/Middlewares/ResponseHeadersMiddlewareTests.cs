// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Omex.Extensions.Hosting.Services.Web.Middlewares;
using Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hosting.Services.Web.UnitTests
{
	[TestClass]
	public class ResponseHeadersMiddlewareTests
	{
		[TestMethod]
		[TestCategory("MiddlewareTests")]
		public async Task InvokeAsync_WithoutActivity_NotFailing()
		{
			string machineId = "MachineIdTestValue";
			string buildVersion = "BuildVersionTestValue";

			TestExecutionContext executionContext = new(machineId, buildVersion);

			ResponseFeatureForCallbacks feature = new();
			HttpContext context = new DefaultHttpContext();
			context.Features.Set<IHttpResponseFeature>(feature);
			IMiddleware middleware = new ResponseHeadersMiddleware(executionContext);

			await middleware.InvokeAsync(context, s => Task.CompletedTask).ConfigureAwait(false);
			await feature.InvokeOnStarting().ConfigureAwait(false);

			Assert.AreEqual(1, executionContext.MachineIdReadCount);
			Assert.AreEqual(1, executionContext.BuildVersionReadCount);

			Assert.AreEqual(machineId, context.Response.Headers["X-Machine"].FirstOrDefault());
			Assert.AreEqual(buildVersion, context.Response.Headers["X-BuildVersion"].FirstOrDefault());
		}
	}
}
