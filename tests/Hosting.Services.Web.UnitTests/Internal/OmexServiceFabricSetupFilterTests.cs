// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Threading;
using System.Threading.Tasks;
using Hosting.Services.Web.UnitTests;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.ServiceFabric.Services.Communication.AspNetCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests.Internal
{
	[TestClass]
	public class OmexServiceFabricSetupFilterTests
	{
		[TestMethod]
		[DataRow(ServiceFabricIntegrationOptions.None, false)]
		[DataRow(ServiceFabricIntegrationOptions.None, true)]
		[DataRow(ServiceFabricIntegrationOptions.UseReverseProxyIntegration, false)]
		[DataRow(ServiceFabricIntegrationOptions.UseReverseProxyIntegration, true)]
		public async Task Configure_ByDefault_FinalizationRunsInlineAsBefore(ServiceFabricIntegrationOptions integrationOptions, bool explicitlyDisabled)
		{
			SimulatedServer.Result result = await ProcessRequestAsync(integrationOptions, yieldBeforeResponseFinalization: explicitlyDisabled ? false : null, tcs => tcs.SetResult());

			Assert.IsTrue(result.FinalizationRanInline, "Pipeline should be unchanged when the option is not enabled");
			Assert.IsTrue(result.PipelineTask.IsCompletedSuccessfully);
		}

		[TestMethod]
		[DataRow(ServiceFabricIntegrationOptions.None)]
		[DataRow(ServiceFabricIntegrationOptions.UseReverseProxyIntegration)]
		public async Task Configure_WhenEnabled_FinalizationDoesNotRunInlineAndContextIsPreserved(ServiceFabricIntegrationOptions integrationOptions)
		{
			SimulatedServer.Result result = await ProcessRequestAsync(integrationOptions, yieldBeforeResponseFinalization: true, tcs => tcs.SetResult());

			Assert.IsFalse(result.FinalizationRanInline, "Finalization should not run on the stack that completed the application");
			Assert.IsTrue(result.PipelineTask.IsCompletedSuccessfully);
			Assert.AreEqual(SimulatedServer.RequestValue, result.RequestScopedValue);
			Assert.IsTrue(result.HttpContextPreserved);
		}

		[TestMethod]
		public async Task Configure_WhenEnabledAndApplicationFails_PropagatesOriginalException()
		{
			InvalidOperationException expected = new("Application failure");

			SimulatedServer.Result result = await ProcessRequestAsync(ServiceFabricIntegrationOptions.None, yieldBeforeResponseFinalization: true, tcs => tcs.SetException(expected));

			Assert.IsFalse(result.FinalizationRanInline);
			Assert.IsTrue(result.PipelineTask.IsFaulted);
			Exception actual = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => result.PipelineTask);
			Assert.AreSame(expected, actual);
		}

		[TestMethod]
		public async Task Configure_WhenEnabledAndApplicationIsCancelled_PropagatesCancellation()
		{
			using CancellationTokenSource source = new();
			source.Cancel();

			SimulatedServer.Result result = await ProcessRequestAsync(ServiceFabricIntegrationOptions.None, yieldBeforeResponseFinalization: true, tcs => tcs.SetCanceled(source.Token));

			Assert.IsFalse(result.FinalizationRanInline);
			Assert.IsTrue(result.PipelineTask.IsCanceled);
			OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(() => result.PipelineTask);
			Assert.AreEqual(source.Token, exception.CancellationToken);
		}

		private static Task<SimulatedServer.Result> ProcessRequestAsync(
			ServiceFabricIntegrationOptions integrationOptions,
			bool? yieldBeforeResponseFinalization,
			Action<TaskCompletionSource> completeApplication)
		{
			ServiceCollection services = new();
			services.AddLogging();
			if (yieldBeforeResponseFinalization.HasValue)
			{
				services.Configure<RequestCompletionOptions>(options => options.YieldBeforeResponseFinalization = yieldBeforeResponseFinalization.Value);
			}

			IServiceProvider provider = services.BuildServiceProvider();
			OmexServiceFabricSetupFilter filter = new(integrationOptions);

			return SimulatedServer.ProcessRequestAsync(
				application => SimulatedServer.BuildPipeline(filter, provider, application),
				completeApplication);
		}
	}
}
