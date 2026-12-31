// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.ServiceFabric.Services.Communication.Runtime;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests.Internal
{
	[TestClass]
	public class OmexKestrelListenerTests
	{
		[TestMethod]
		[DataRow("somehost1", 483, new[] { "https://[::]:20081", "https://[::]:80", "https://[::]:483" }, "https://somehost1:483")]
		[DataRow("somehost2", 8082, new[] { "https://+:8081", "https://+:8082", "https://+:8083" }, "https://somehost2:8082")]
		public async Task OpenAsync_ReturnsProperAddress(string host, int port, string[] addresses, string expected)
		{
			string actual = await CreateListener(host, port, addresses).OpenAsync(CancellationToken.None);
			Assert.AreEqual(expected, actual);
		}

		[TestMethod]
		public async Task CloseAsyncAndAbort_NotFailing()
		{
			ICommunicationListener listener = CreateListener(addresses: "https://localhost:80");
			await listener.CloseAsync(CancellationToken.None);
			listener.Abort();
		}

		private static ICommunicationListener CreateListener(string publishAddress = "localhost", int port = 80, params string[] addresses)
		{
			ServerAddressesFeature addressesFeature = new();
			foreach (string address in addresses)
			{
				addressesFeature.Addresses.Add(address);
			}

			FeatureCollection features = new();
			features.Set<IServerAddressesFeature>(addressesFeature);

			return new OmexKestrelListener(new TestServer(features), publishAddress, port);
		}

		private sealed class TestServer(IFeatureCollection features) : IServer
		{
			public IFeatureCollection Features { get; } = features;

			public Task StartAsync<TContext>(IHttpApplication<TContext> application, CancellationToken cancellationToken) where TContext : notnull =>
				throw new NotSupportedException();

			public Task StopAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

			public void Dispose() => throw new NotSupportedException();
		}
	}
}
