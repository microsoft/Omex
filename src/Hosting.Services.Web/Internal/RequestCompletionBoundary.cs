// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web
{
	/// <summary>
	/// Middleware that makes the server continue after the request pipeline from a fresh thread pool work item,
	/// instead of inline on the stack that completed the pipeline
	/// </summary>
	internal static class RequestCompletionBoundary
	{
		internal static RequestDelegate Create(RequestDelegate next) =>
			async context =>
			{
				try
				{
					await next(context).ConfigureAwait(false);
				}
				finally
				{
					// Neither ConfigureAwait(false) nor ForceYielding on the pipeline task prevents this method from resuming inline
					// when that task completes later, so yield on a separate completed task. Exceptions and cancellation still propagate.
					await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
				}
			};
	}
}
