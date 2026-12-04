// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hosting.Services.Web.UnitTests
{
	/// <summary>
	/// Simulates a server (like Kestrel) that awaits the request pipeline and then finalizes the response,
	/// recording whether finalization ran inline on the stack that completed the application's pending task
	/// </summary>
	internal static class SimulatedServer
	{
		internal const string RequestValue = "request";

		internal const string CompleterValue = "completer";

		[ThreadStatic]
		private static bool t_isCompletingApplication;

		private static readonly AsyncLocal<string?> s_requestScopedValue = new();

		internal static RequestDelegate BuildPipeline(IStartupFilter filter, IServiceProvider services, RequestDelegate application)
		{
			ApplicationBuilder builder = new(services);
			filter.Configure(app => app.Run(application))(builder);
			return builder.Build();
		}

		internal static async Task<Result> ProcessRequestAsync(Func<RequestDelegate, RequestDelegate> buildPipeline, Action<TaskCompletionSource> completeApplication)
		{
			TaskCompletionSource application = new();
			Task<Result> server = RunServerAsync(buildPipeline(_ => application.Task), new DefaultHttpContext());
			Assert.IsFalse(server.IsCompleted, "Server should wait for the pending application task");

			s_requestScopedValue.Value = CompleterValue;
			t_isCompletingApplication = true;
			try
			{
				completeApplication(application);
			}
			finally
			{
				t_isCompletingApplication = false;
			}

			return await server.ConfigureAwait(false);
		}

		private static async Task<Result> RunServerAsync(RequestDelegate pipeline, HttpContext context)
		{
			s_requestScopedValue.Value = RequestValue;
			HttpContextAccessor accessor = new() { HttpContext = context };

			Task pipelineTask = pipeline(context);
			await pipelineTask.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

			// Response finalization would start here
			return new Result(t_isCompletingApplication, pipelineTask, s_requestScopedValue.Value, ReferenceEquals(context, accessor.HttpContext));
		}

		internal sealed record Result(bool FinalizationRanInline, Task PipelineTask, string? RequestScopedValue, bool HttpContextPreserved);
	}
}
