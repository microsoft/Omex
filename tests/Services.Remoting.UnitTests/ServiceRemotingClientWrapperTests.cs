// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Fabric;
using System.Threading.Tasks;
using Microsoft.Omex.Extensions.Services.Remoting.Client;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ServiceFabric.Mocks;

namespace Services.Remoting
{
	[TestClass]
	public class ServiceRemotingClientWrapperTests
	{
		[TestMethod]
		public void Constructor_SetClientProperties()
		{
			string listenerName = nameof(Constructor_SetClientProperties);
			ResolvedServiceEndpoint endpoint = MockQueryPartitionFactory.CreateResolvedServiceEndpoint(string.Empty);
			ResolvedServicePartition partition = MockQueryPartitionFactory.CreateResolvedServicePartition(
				new Uri("https://localhost"),
				new List<ResolvedServiceEndpoint>());
			RecordingRemotingClient client = new()
			{
				ListenerName = listenerName,
				Endpoint = endpoint,
				ResolvedServicePartition = partition
			};

			ServiceRemotingClientWrapper wrapper = new(client);
			Assert.AreSame(client, wrapper.Client);
			Assert.AreEqual(listenerName, wrapper.ListenerName);
			Assert.AreEqual(endpoint, wrapper.Endpoint);
			Assert.AreEqual(partition, wrapper.ResolvedServicePartition);
		}

		[TestMethod]
		public void Constructor_SendOneWay_PropagateCalls()
		{
			IServiceRemotingRequestMessage request = CreateMessage();
			RecordingRemotingClient client = new();
			ServiceRemotingClientWrapper wrapper = new(client);

			wrapper.SendOneWay(request);

			Assert.HasCount(1, client.OneWayRequests);
			Assert.AreSame(request, client.OneWayRequests[0]);
		}

		[TestMethod]
		public async Task Constructor_RequestResponseAsync_PropagateCalls()
		{
			IServiceRemotingResponseMessage expectedResponse = new TestRemotingResponseMessage();
			IServiceRemotingRequestMessage request = CreateMessage();
			RecordingRemotingClient client = new() { Response = expectedResponse };

			ServiceRemotingClientWrapper wrapper = new(client);

			IServiceRemotingResponseMessage response = await wrapper.RequestResponseAsync(request);

			Assert.HasCount(1, client.ResponseRequests);
			Assert.AreSame(request, client.ResponseRequests[0]);
			Assert.AreSame(expectedResponse, response);
		}

		[TestMethod]
		public void Constructor_SendOneWay_ReportsException()
		{
			ArithmeticException exception = new();
			IServiceRemotingRequestMessage request = CreateMessage();
			RecordingRemotingClient client = new() { Error = exception };
			(DiagnosticListener listener, MockObserver observer) = MockObserver.CreateListener();
			ServiceRemotingClientWrapper wrapper = new(client, listener);

			Assert.ThrowsExactly<ArithmeticException>(() => wrapper.SendOneWay(request));
			Assert.HasCount(1, client.OneWayRequests);
			Assert.AreSame(request, client.OneWayRequests[0]);
			observer.AssertException(exception);
		}

		[TestMethod]
		public async Task Constructor_RequestResponseAsync_ReportsException()
		{
			ArithmeticException exception = new();
			IServiceRemotingRequestMessage request = CreateMessage();
			RecordingRemotingClient client = new() { Error = exception };
			(DiagnosticListener listener, MockObserver observer) = MockObserver.CreateListener();
			ServiceRemotingClientWrapper wrapper = new(client, listener);

			await Assert.ThrowsExactlyAsync<ArithmeticException>(() => wrapper.RequestResponseAsync(request));
			Assert.HasCount(1, client.ResponseRequests);
			Assert.AreSame(request, client.ResponseRequests[0]);
			observer.AssertException(exception);
		}

		private static IServiceRemotingRequestMessage CreateMessage() =>
			new TestRemotingRequestMessage(withHeader: true);

		private sealed class TestRemotingResponseMessage : IServiceRemotingResponseMessage
		{
			public IServiceRemotingResponseMessageHeader GetHeader() => throw new NotSupportedException();

			public IServiceRemotingResponseMessageBody GetBody() => throw new NotSupportedException();
		}
	}
}
