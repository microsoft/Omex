// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using Microsoft.ServiceFabric.Services.Remoting.V2;

namespace Services.Remoting
{
	internal sealed class TestRemotingRequestMessage(bool withHeader = false) : IServiceRemotingRequestMessage
	{
		private readonly TestRequestHeader? m_header = withHeader ? new() : null;

		public IServiceRemotingRequestMessageHeader GetHeader() => m_header ?? throw new NotSupportedException();

		public IServiceRemotingRequestMessageBody GetBody() => throw new NotSupportedException();

		private sealed class TestRequestHeader : IServiceRemotingRequestMessageHeader
		{
			private readonly Dictionary<string, byte[]> m_headers = new();

			public int MethodId { get; set; }

			public int InterfaceId { get; set; }

			public Guid RequestId { get; set; }

			public string? InvocationId { get; set; }

			public string? MethodName { get; set; }

			public void AddHeader(string headerName, byte[] headerValue) => m_headers.Add(headerName, headerValue);

			public bool TryGetHeaderValue(string headerName, out byte[]? headerValue) => m_headers.TryGetValue(headerName, out headerValue);
		}
	}
}
