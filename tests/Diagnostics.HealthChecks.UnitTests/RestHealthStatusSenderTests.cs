// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Omex.Extensions.Abstractions.ExecutionContext;
using Microsoft.Omex.Extensions.ServiceFabricGuest.Abstractions;
using Microsoft.ServiceFabric.Client;
using Microsoft.ServiceFabric.Client.Http;
using Microsoft.ServiceFabric.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Diagnostics.HealthChecks.UnitTests
{
	[TestClass]
	public class RestHealthStatusSenderTests
	{
		[TestMethod]
		public async Task IntializeAsync_CreatesClientOnce()
		{
			using SenderInfo context = new();

			await context.Sender.IntializeAsync(default);
			Assert.AreEqual(1, context.ClientWrapper.GetCallCount, "SF Client created during initialization");

			await context.Sender.IntializeAsync(default);
			Assert.AreEqual(1, context.ClientWrapper.GetCallCount, "SF Client should not be created on second call");
		}

		[TestMethod]
		public async Task SendStatusAsync_WhenNotInitialized_Throws()
		{
			using SenderInfo context = new();

			await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
				context.Sender.SendStatusAsync("HealthCheckName", HealthStatus.Healthy, "SomeDescription", default));
		}

		[TestMethod]
		public async Task SendStatusAsync_WhenUnsupportedStateUsed_Trows()
		{
			using SenderInfo context = new();
			HealthStatus unsupportedHealthStatus = (HealthStatus)int.MinValue;

			await context.Sender.IntializeAsync(default);
			await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
				context.Sender.SendStatusAsync("HealthCheckName", unsupportedHealthStatus, "SomeDescription", default));
		}

		[TestMethod]
		public async Task SendStatusAsync_ReportsHealthCorrectly()
		{
			(string name, string description, HealthStatus status, HealthState expected)[] checks = new[]
			{
				("HealthyCheck", "HealthDescription", HealthStatus.Healthy, HealthState.Ok),
				("DegradedCheck", "DegradedDescription", HealthStatus.Degraded, HealthState.Warning),
				("UnhealthyCheck", "UnhealthyDescription", HealthStatus.Unhealthy, HealthState.Error),
			};

			using SenderInfo context = new();
			await context.Sender.IntializeAsync(default);

			foreach ((string name, string description, HealthStatus status, _) in checks)
			{
				await context.Sender.SendStatusAsync(name, status, description, default);
			}

			foreach ((string name, string description, _, HealthState expected) in checks)
			{
				Assert.IsTrue(context.Transport.ReportedState.TryGetValue(name, out NodeHealthReport? result));
				Assert.IsNotNull(result);
				Assert.AreEqual(name, result.Property);
				Assert.AreEqual(description, result.Description);
				Assert.AreEqual(expected, result.HealthState);
			}
		}

		private sealed class SenderInfo : IDisposable
		{
			public SenderInfo()
			{
				ClientWrapper = new(Transport);
				Sender = new(ClientWrapper, new TestExecutionContext());
			}

			public RecordingNodeHealthHandler Transport { get; } = new();

			public CountingServiceFabricClientWrapper ClientWrapper { get; }

			public RestHealthStatusSender Sender { get; }

			public void Dispose() => Transport.Dispose();
		}

		private sealed class CountingServiceFabricClientWrapper(RecordingNodeHealthHandler transport) : IServiceFabricClientWrapper
		{
			public int GetCallCount { get; private set; }

			public Task<IServiceFabricClient> GetAsync(CancellationToken token)
			{
				GetCallCount++;

				return new ServiceFabricClientBuilder()
					.UseEndpoints(new Uri("http://localhost:19080"))
					.ConfigureHttpClientSettings(new HttpClientHandler(), transport)
					.BuildAsync(token);
			}
		}

		private sealed class RecordingNodeHealthHandler : DelegatingHandler
		{
			public Dictionary<string, NodeHealthReport> ReportedState { get; } = new();

			protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			{
				Assert.IsNotNull(request.RequestUri);
				Assert.AreEqual(HttpMethod.Post, request.Method);
				StringAssert.Contains(request.RequestUri.AbsolutePath, "/Nodes/TestNodeName/$/ReportHealth");
				Assert.IsNotNull(request.Content);

				using JsonDocument body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
				JsonElement report = body.RootElement;
				string? property = report.GetProperty("Property").GetString();
				Assert.IsNotNull(property);
				string? description = report.GetProperty("Description").GetString();
				HealthState state = Enum.Parse<HealthState>(report.GetProperty("HealthState").GetString()!);
				ReportedState[property] = new(property, description, state);

				return new HttpResponseMessage(HttpStatusCode.OK);
			}
		}

		private sealed record NodeHealthReport(string Property, string? Description, HealthState HealthState);

		private sealed class TestExecutionContext : IExecutionContext
		{
			public string NodeName => "TestNodeName";

			public string BuildVersion => throw new NotSupportedException();

			public string DeploymentSlice => throw new NotSupportedException();

			public string EnvironmentName => throw new NotSupportedException();

			public bool IsCanary => throw new NotSupportedException();

			public bool IsPrivateDeployment => throw new NotSupportedException();

			public string Cluster => throw new NotSupportedException();

			public IPAddress ClusterIpAddress => throw new NotSupportedException();

			public string MachineId => throw new NotSupportedException();

			public string ApplicationName => throw new NotSupportedException();

			public string RegionName => throw new NotSupportedException();

			public string RegionShortName => throw new NotSupportedException();

			public string ServiceName => throw new NotSupportedException();
		}
	}
}
