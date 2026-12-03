// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.ServiceFabric.Services.Communication.AspNetCore;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web
{
	internal class OmexServiceFabricSetupFilter : IStartupFilter
	{
		private readonly ServiceFabricIntegrationOptions m_options;

		internal OmexServiceFabricSetupFilter(ServiceFabricIntegrationOptions options) => m_options = options;

		public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
		{
			return app =>
			{
				RequestCompletionOptions? requestCompletionOptions = app.ApplicationServices.GetService<IOptions<RequestCompletionOptions>>()?.Value;
				if (requestCompletionOptions?.YieldBeforeResponseFinalization == true)
				{
					// Registered first so it wraps everything else in the request pipeline
					app.Use(RequestCompletionBoundary.Create);
				}

				if (m_options.HasFlag(ServiceFabricIntegrationOptions.UseReverseProxyIntegration))
				{
					app.UseServiceFabricReverseProxyIntegrationMiddleware();
				}
				next(app);
			};
		}
	}
}
