// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Fabric.Health;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Omex.Extensions.Abstractions.Accessors;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Diagnostics.HealthChecks.UnitTests
{
	[TestClass]
	public class ServiceContextHealthStatusSenderTests
	{
		[TestMethod]
		public async Task PublishAsync_WhenPartitionIsNotAvailable_ReturnsGracefully()
		{
			// Arrange.
			ServiceContextHealthStatusSender senderWithoutPartition = CreateSender(null);

			// Act.
			bool isInitialized = await senderWithoutPartition.IntializeAsync(default);

			// Assert.
			// If we are here, PublishAsync didn't explode.
			Assert.IsFalse(isInitialized);
		}

		[TestMethod]
		public async Task PublishAsync_WhenStatefulPartitionIsClosed_ReturnsGracefully()
		{
			// Arrange.
			IHealthStatusSender sender = CreateSenderForStateful(closed: true).Sender;

			// Act.
			await InializeAndSendHealthAsync(sender);

			// Assert.
			// If we are here, PublishAsync didn't explode.
		}

		[TestMethod]
		public async Task PublishAsync_WhenStatelessPartitionIsClosed_ReturnsGracefully()
		{
			// Arrange.
			IHealthStatusSender sender = CreateSenderForStateless(closed: true).Sender;

			// Act.
			await InializeAndSendHealthAsync(sender);

			// Assert.
			// If we are here, PublishAsync didn't explode.
		}

		[TestMethod]
		public async Task PublishAsync_ForStatefulServicePartition_ReportsReplicaHealth()
		{
			// Arrange.
			SenderContext context = CreateSenderForStateful();

			// Act.
			await InializeAndSendHealthAsync(context.Sender);

			// Assert.
			Assert.IsTrue(context.ReportedState.ContainsKey("SomeCheck"));
		}

		[TestMethod]
		public async Task PublishAsync_ForStatelessServicePartition_ReportsInstanceHealth()
		{
			// Arrange.
			SenderContext context = CreateSenderForStateless();

			// Act.
			await InializeAndSendHealthAsync(context.Sender);

			// Assert.
			Assert.IsTrue(context.ReportedState.ContainsKey("SomeCheck"));
		}

		[TestMethod]
		public async Task PublishAsync_ForUnknownPartitionType_ThrowsArgumentException()
		{
			// Arrange.
			IServicePartition partition = new TestPartition();
			ServiceContextHealthStatusSender sender = CreateSender(partition);

			// Act.
			Task act() => sender.IntializeAsync(default);

			// Assert.
			ArgumentException actualException = await Assert.ThrowsExactlyAsync<ArgumentException>(act);
			StringAssert.Contains(actualException.Message, partition.GetType().ToString());
		}

		[TestMethod]
		[DynamicData(nameof(StatusSenders))]
		public async Task SendStatusAsync_WhenUnsupportedStateUsed_Trows(SenderContext context)
		{
			await context.Sender.IntializeAsync(default);
			HealthStatus unsupportedHealthStatus = (HealthStatus)int.MinValue;

			await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
				context.Sender.SendStatusAsync("HealthCheckName", unsupportedHealthStatus, "SomeDescription", default));
		}

		[TestMethod]
		[DynamicData(nameof(StatusSenders))]
		public async Task SendStatusAsync_ReportsHealthCorrectly(SenderContext context)
		{
			(string name, string description, HealthStatus status, HealthState expected)[] checks = new[]
			{
				("HealthyCheck", "HealthDescription", HealthStatus.Healthy, HealthState.Ok),
				("DegradedCheck", "DegradedDescription", HealthStatus.Degraded, HealthState.Warning),
				("UnhealthyCheck", "UnhealthyDescription", HealthStatus.Unhealthy, HealthState.Error),
			};

			await context.Sender.IntializeAsync(default);

			foreach ((string name, string description, HealthStatus status, _) in checks)
			{
				await context.Sender.SendStatusAsync(name, status, description, default);
			}

			foreach ((string name, string description, _, HealthState expected) in checks)
			{
				Assert.IsTrue(context.ReportedState.TryGetValue(name, out HealthInformation? result));
				Assert.IsNotNull(result);
				Assert.AreEqual(name, result.Property);
				Assert.AreEqual(description, result.Description);
				Assert.AreEqual(expected, result.HealthState);
			}
		}

		[TestMethod]
		[DynamicData(nameof(StatusSenders))]
		public async Task SendStatusAsync_WhenNotInitialized_Throws(SenderContext context)
		{
			await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
				context.Sender.SendStatusAsync("HealthCheckName", HealthStatus.Healthy, "SomeDescription", default));
		}

		private async Task InializeAndSendHealthAsync(IHealthStatusSender sender)
		{
			await sender.IntializeAsync(default);
			await sender.SendStatusAsync("SomeCheck", HealthStatus.Healthy, "DumyDescription", default);
		}

		public static IEnumerable<object[]> StatusSenders()
		{
			yield return new object[] { CreateSenderForStateful() };
			yield return new object[] { CreateSenderForStateless() };
		}

		private static SenderContext CreateSenderForStateful(bool closed = false)
		{
			RecordingStatefulPartition partition = new(closed);
			return new(CreateSender(partition), partition.ReportedState);
		}

		private static SenderContext CreateSenderForStateless(bool closed = false)
		{
			RecordingStatelessPartition partition = new(closed);
			return new(CreateSender(partition), partition.ReportedState);
		}

		private static ServiceContextHealthStatusSender CreateSender(IServicePartition? partition) =>
			new(new Accessor<IServicePartition>(partition), new NullLogger<ServiceContextHealthStatusSender>());


		public record SenderContext(
			IHealthStatusSender Sender,
			IDictionary<string, HealthInformation> ReportedState);

		private class TestPartition : IServicePartition
		{
			public ServicePartitionInformation PartitionInfo => throw new NotSupportedException();

			public void ReportLoad(IEnumerable<LoadMetric> metrics) => throw new NotSupportedException();

			public void ReportFault(FaultType faultType) => throw new NotSupportedException();

			public void ReportMoveCost(MoveCost moveCost) => throw new NotSupportedException();

			public void ReportPartitionHealth(HealthInformation healthInfo) => throw new NotSupportedException();

			public void ReportPartitionHealth(HealthInformation healthInfo, HealthReportSendOptions sendOptions) => throw new NotSupportedException();
		}

		private abstract class RecordingPartition(bool closed) : TestPartition
		{
			public Dictionary<string, HealthInformation> ReportedState { get; } = new();

			protected void Record(HealthInformation info)
			{
				if (closed)
				{
					throw new FabricObjectClosedException();
				}

				ReportedState[info.Property] = info;
			}
		}

		private sealed class RecordingStatefulPartition(bool closed) : RecordingPartition(closed), IStatefulServicePartition
		{
			public PartitionAccessStatus ReadStatus => throw new NotSupportedException();

			public PartitionAccessStatus WriteStatus => throw new NotSupportedException();

			public FabricReplicator CreateReplicator(IStateProvider stateProvider, ReplicatorSettings replicatorSettings) =>
				throw new NotSupportedException();

			public void ReportReplicaHealth(HealthInformation healthInfo) => Record(healthInfo);

			public void ReportReplicaHealth(HealthInformation healthInfo, HealthReportSendOptions sendOptions) => throw new NotSupportedException();
		}

		private sealed class RecordingStatelessPartition(bool closed) : RecordingPartition(closed), IStatelessServicePartition
		{
			public void ReportInstanceHealth(HealthInformation healthInfo) => Record(healthInfo);

			public void ReportInstanceHealth(HealthInformation healthInfo, HealthReportSendOptions sendOptions) => throw new NotSupportedException();

			public void ReportCompletion() => throw new NotSupportedException();
		}
	}
}
