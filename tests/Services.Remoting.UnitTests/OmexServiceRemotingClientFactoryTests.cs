// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Omex.Extensions.Services.Remoting.Client;
using Microsoft.ServiceFabric.Services.Client;
using Microsoft.ServiceFabric.Services.Communication.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ServiceFabric.Mocks;

namespace Services.Remoting
{
	[TestClass]
	public class OmexServiceRemotingClientFactoryTests
	{
		[TestMethod]
		public void GetRemotingMessageBodyFactory_PropagatesCalls()
		{
			IServiceRemotingMessageBodyFactory expectedResult = new ServiceRemotingDataContractSerializationProvider().CreateMessageBodyFactory();
			RecordingClientFactory factory = new() { BodyFactory = expectedResult };
			OmexServiceRemotingClientFactory wrapper = new(factory);

			IServiceRemotingMessageBodyFactory actualResult = wrapper.GetRemotingMessageBodyFactory();

			Assert.AreEqual(1, factory.GetBodyFactoryCalls);
			Assert.AreSame(expectedResult, actualResult);
		}

		[TestMethod]
		public async Task GetClientAsync_UsingUri_WrapsClient()
		{
			Uri serviceUri = new("https://localhost");
			ServicePartitionKey partitionKey = new("test-partition");
			TargetReplicaSelector targetReplicaSelector = TargetReplicaSelector.PrimaryReplica;
			string listenerName = nameof(GetClientAsync_UsingUri_WrapsClient);
			OperationRetrySettings retrySettings = new();
			using CancellationTokenSource cancellation = new();
			CancellationToken cancellationToken = cancellation.Token;
			IServiceRemotingClient expectedResult = new RecordingRemotingClient();
			RecordingClientFactory factory = new() { ClientByUri = expectedResult };
			OmexServiceRemotingClientFactory wrapper = new(factory);

			IServiceRemotingClient actualResult = await wrapper.GetClientAsync(
				serviceUri,
				partitionKey,
				targetReplicaSelector,
				listenerName,
				retrySettings,
				cancellationToken).ConfigureAwait(false);

			Assert.HasCount(1, factory.GetClientByUriCalls);
			Assert.AreEqual((serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellationToken), factory.GetClientByUriCalls[0]);
			Assert.IsInstanceOfType(actualResult, typeof(ServiceRemotingClientWrapper));
			Assert.AreSame(expectedResult, OmexServiceRemotingClientFactory.Unwrap(actualResult));
		}

		[TestMethod]
		public async Task GetClientAsync_UsingPreviousRsp_WrapsClient()
		{
			ResolvedServicePartition previousRsp = MockQueryPartitionFactory.CreateResolvedServicePartition(
				new Uri("https://localhost"),
				new List<ResolvedServiceEndpoint>());
			TargetReplicaSelector targetReplicaSelector = TargetReplicaSelector.PrimaryReplica;
			string listenerName = nameof(GetClientAsync_UsingPreviousRsp_WrapsClient);
			OperationRetrySettings retrySettings = new();
			using CancellationTokenSource cancellation = new();
			CancellationToken cancellationToken = cancellation.Token;
			IServiceRemotingClient expectedResult = new RecordingRemotingClient();
			RecordingClientFactory factory = new() { ClientByPartition = expectedResult };
			OmexServiceRemotingClientFactory wrapper = new(factory);

			IServiceRemotingClient actualResult = await wrapper.GetClientAsync(
				previousRsp,
				targetReplicaSelector,
				listenerName,
				retrySettings,
				cancellationToken).ConfigureAwait(false);

			Assert.HasCount(1, factory.GetClientByPartitionCalls);
			Assert.AreEqual((previousRsp, targetReplicaSelector, listenerName, retrySettings, cancellationToken), factory.GetClientByPartitionCalls[0]);
			Assert.IsInstanceOfType(actualResult, typeof(ServiceRemotingClientWrapper));
			Assert.AreSame(expectedResult, OmexServiceRemotingClientFactory.Unwrap(actualResult));
		}

		[TestMethod]
		public async Task ReportOperationExceptionAsync_PropagatesCalls()
		{
			IServiceRemotingClient client = new RecordingRemotingClient();
			ExceptionInformation exceptionInformation = new(new FileNotFoundException());
			OperationRetrySettings retrySettings = new();
			using CancellationTokenSource cancellation = new();
			CancellationToken cancellationToken = cancellation.Token;
			OperationRetryControl expectedResult = new();
			RecordingClientFactory factory = new() { RetryControl = expectedResult };
			OmexServiceRemotingClientFactory wrapper = new(factory);

			OperationRetryControl actualResult = await wrapper.ReportOperationExceptionAsync(
				client,
				exceptionInformation,
				retrySettings,
				cancellationToken).ConfigureAwait(false);

			Assert.HasCount(1, factory.ReportExceptionCalls);
			Assert.AreEqual((client, exceptionInformation, retrySettings, cancellationToken), factory.ReportExceptionCalls[0]);
			Assert.AreEqual(expectedResult, actualResult);
		}

		private sealed class RecordingClientFactory : IServiceRemotingClientFactory
		{
			public event EventHandler<CommunicationClientEventArgs<IServiceRemotingClient>>? ClientConnected
			{
				add { }
				remove { }
			}

			public event EventHandler<CommunicationClientEventArgs<IServiceRemotingClient>>? ClientDisconnected
			{
				add { }
				remove { }
			}

			public IServiceRemotingMessageBodyFactory? BodyFactory { get; init; }

			public IServiceRemotingClient? ClientByUri { get; init; }

			public IServiceRemotingClient? ClientByPartition { get; init; }

			public OperationRetryControl? RetryControl { get; init; }

			public int GetBodyFactoryCalls { get; private set; }

			public List<(Uri, ServicePartitionKey, TargetReplicaSelector, string, OperationRetrySettings, CancellationToken)> GetClientByUriCalls { get; } = [];

			public List<(ResolvedServicePartition, TargetReplicaSelector, string, OperationRetrySettings, CancellationToken)> GetClientByPartitionCalls { get; } = [];

			public List<(IServiceRemotingClient, ExceptionInformation, OperationRetrySettings, CancellationToken)> ReportExceptionCalls { get; } = [];

			public IServiceRemotingMessageBodyFactory GetRemotingMessageBodyFactory()
			{
				GetBodyFactoryCalls++;
				return BodyFactory ?? throw new NotSupportedException();
			}

			public Task<IServiceRemotingClient> GetClientAsync(
				Uri serviceUri,
				ServicePartitionKey partitionKey,
				TargetReplicaSelector targetReplicaSelector,
				string listenerName,
				OperationRetrySettings retrySettings,
				CancellationToken cancellationToken)
			{
				GetClientByUriCalls.Add((serviceUri, partitionKey, targetReplicaSelector, listenerName, retrySettings, cancellationToken));
				return Task.FromResult(ClientByUri ?? throw new NotSupportedException());
			}

			public Task<IServiceRemotingClient> GetClientAsync(
				ResolvedServicePartition previousRsp,
				TargetReplicaSelector targetReplicaSelector,
				string listenerName,
				OperationRetrySettings retrySettings,
				CancellationToken cancellationToken)
			{
				GetClientByPartitionCalls.Add((previousRsp, targetReplicaSelector, listenerName, retrySettings, cancellationToken));
				return Task.FromResult(ClientByPartition ?? throw new NotSupportedException());
			}

			public Task<OperationRetryControl> ReportOperationExceptionAsync(
				IServiceRemotingClient client,
				ExceptionInformation exceptionInformation,
				OperationRetrySettings retrySettings,
				CancellationToken cancellationToken)
			{
				ReportExceptionCalls.Add((client, exceptionInformation, retrySettings, cancellationToken));
				return Task.FromResult(RetryControl ?? throw new NotSupportedException());
			}
		}
	}
}
