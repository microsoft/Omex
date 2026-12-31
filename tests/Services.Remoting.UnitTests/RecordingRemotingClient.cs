// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Fabric;
using System.Threading.Tasks;
using Microsoft.ServiceFabric.Services.Remoting.V2;
using Microsoft.ServiceFabric.Services.Remoting.V2.Client;

namespace Services.Remoting
{
	internal sealed class RecordingRemotingClient : IServiceRemotingClient
	{
		public string ListenerName { get; set; } = string.Empty;

		public ResolvedServiceEndpoint Endpoint { get; set; } = null!;

		public ResolvedServicePartition ResolvedServicePartition { get; set; } = null!;

		public List<IServiceRemotingRequestMessage> OneWayRequests { get; } = [];

		public List<IServiceRemotingRequestMessage> ResponseRequests { get; } = [];

		public IServiceRemotingResponseMessage? Response { get; init; }

		public Exception? Error { get; init; }

		public void SendOneWay(IServiceRemotingRequestMessage requestMessage)
		{
			OneWayRequests.Add(requestMessage);
			if (Error != null)
			{
				throw Error;
			}
		}

		public Task<IServiceRemotingResponseMessage> RequestResponseAsync(IServiceRemotingRequestMessage requestMessage)
		{
			ResponseRequests.Add(requestMessage);
			if (Error != null)
			{
				throw Error;
			}

			return Task.FromResult(Response ?? throw new NotSupportedException());
		}
	}
}
