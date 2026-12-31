// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests.Filters;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Filters;
using Microsoft.Omex.Extensions.FeatureManagement.Filters.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class IPAddressFilterTests
{
	private const string TestFeatureName = "TestFeature";
	private readonly HttpContextAccessor m_httpContextAccessor;
	private readonly TestIPRangeProvider m_ipRangeProvider = new();
	private readonly RecordingLogger<IPAddressFilter> m_logger = new();
	private readonly IPAddressFilter m_filter;
	private readonly FeatureFilterEvaluationContext m_context;
	private readonly DefaultHttpContext m_httpContext;

	public IPAddressFilterTests()
	{
		// Setup IP ranges for tests.
		IPNetwork[] ipRanges =
		[
			IPNetwork.Parse("10.0.0.0/8"),
			IPNetwork.Parse("172.16.0.0/12"),
		];

		m_ipRangeProvider.Ranges["TESTIPS"] = ipRanges;
		m_ipRangeProvider.Ranges["testips"] = ipRanges;

		m_httpContext = new();
		m_httpContextAccessor = new() { HttpContext = m_httpContext };
		m_filter = new(m_httpContextAccessor, m_ipRangeProvider, m_logger);
		m_context = new()
		{
			FeatureName = TestFeatureName,
			Parameters = new ConfigurationBuilder().Build(),
		};
	}

	[TestCleanup]
	public void ClearHttpContext() => m_httpContextAccessor.HttpContext = null;

	#region EvaluateAsync

	[TestMethod]
	public async Task EvaluateAsync_WhenAllowedRangeIsNull_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", string.Empty },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenHttpContextIsNull_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;
		m_httpContextAccessor.HttpContext = null;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenForwardedIpIsLoopbackAndProxyIsLocal_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;
		m_httpContext.Request.Headers["X-Forwarded-For"] = IPAddress.Loopback.ToString();
		m_httpContext.Connection.RemoteIpAddress = IPAddress.Loopback;
		m_httpContext.Connection.LocalIpAddress = IPAddress.Loopback;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenRemoteIpAddressIsNull_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenIpIsInRange_ReturnsTrue()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// Use one of the test IPs from the static list.
		IPAddress testIp = IPAddress.Parse("10.1.1.1");
		m_httpContext.Connection.RemoteIpAddress = testIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
		VerifyIPRangeLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenIpIsNotInRange_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// Use a non-test IP.
		IPAddress nonTestIp = IPAddress.Parse("203.0.113.10");
		m_httpContext.Connection.RemoteIpAddress = nonTestIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenAllowedRangeIsNotTestIPs_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "SomeOtherRange" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;
		m_ipRangeProvider.Ranges["SomeOtherRange"] = null;

		// Use a test IP, but the range is not set to TESTIPS.
		IPAddress testIp = IPAddress.Parse("10.1.1.1");
		m_httpContext.Connection.RemoteIpAddress = testIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenCustomIPRangeIsConfigured_ReturnsTrue()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "CUSTOMRANGE" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// Setup custom IP range.
		IPNetwork[] customRanges =
		[
			IPNetwork.Parse("10.0.0.0/8"),
			IPNetwork.Parse("192.168.0.0/16"),
		];

		m_ipRangeProvider.Ranges["CUSTOMRANGE"] = customRanges;

		// Use an IP that is in the custom range.
		IPAddress customRangeIp = IPAddress.Parse("10.1.1.1");
		m_httpContext.Connection.RemoteIpAddress = customRangeIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
		VerifyIPRangeLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenForwardedAddressIsInRangeAndRemoteAddressIsNot_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		IPAddress forwardedIp = IPAddress.Parse("10.1.1.1");
		m_httpContext.Request.Headers["X-Forwarded-For"] = forwardedIp.ToString();
		m_httpContext.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenAllowedRangeIsTestIPsCaseInsensitive_ReturnsTrue()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "testips" }, // lowercase
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		IPAddress testIp = IPAddress.Parse("10.1.1.1");
		m_httpContext.Connection.RemoteIpAddress = testIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
		VerifyIPRangeLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenProviderReturnsEmptyArray_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "EMPTYRANGE" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;
		m_ipRangeProvider.Ranges["EMPTYRANGE"] = [];

		// Use any IP address.
		IPAddress testIp = IPAddress.Parse("203.0.113.10");
		m_httpContext.Connection.RemoteIpAddress = testIp;

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	[TestMethod]
	[DataRow("10.1.1.1")]
	[DataRow("203.0.113.10")]
	[DataRow("127.0.0.1")]
	public async Task EvaluateAsync_WhenCalled_DoesNotLogIPAddress(string ipAddress)
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
		{
			{ "AllowedRange", "TESTIPS" },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;
		m_httpContext.Connection.RemoteIpAddress = IPAddress.Parse(ipAddress);

		// ACT
		await m_filter.EvaluateAsync(m_context);

		// ASSERT
		// Ensure that none of the logged messages contain the literal IP address.
		IEnumerable<string> loggedMessages = m_logger.Entries.Select(entry => entry.Message ?? string.Empty);
		foreach (string message in loggedMessages)
		{
			Assert.IsFalse(message.Contains(ipAddress, StringComparison.Ordinal), $"Log message should not contain IP address '{ipAddress}', but was: '{message}'.");
		}
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenHeaderHasMultipleForwardedIPs_IgnoresHeader()
	{
		// ARRANGE
		Dictionary<string, string?> configValues = new()
			{
				{ "AllowedRange", "TESTIPS" },
			};
		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();
		m_context.Parameters = configuration;

		m_httpContext.Request.Headers["X-Forwarded-For"] = "10.1.1.1,203.0.113.10";
		m_httpContext.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
		VerifyIPRangeLogging(false);
	}

	#endregion

	private void VerifyLogging(bool expectedIsEnabled) =>
		Assert.AreEqual(1, m_logger.Entries.Count(entry => entry.Level == LogLevel.Information
			&& string.Equals(entry.Message, $"IPAddressFilter returning '{expectedIsEnabled}' for '{TestFeatureName}'.", StringComparison.Ordinal)));

	private void VerifyIPRangeLogging(bool isAllowed)
	{
		string verb = isAllowed ? "allowed" : "blocked";
		Assert.AreEqual(1, m_logger.Entries.Count(entry => entry.Level == LogLevel.Information
			&& string.Equals(entry.Message, $"IPAddressFilter '{verb}' access to '{TestFeatureName}'.", StringComparison.Ordinal)));
	}

	private sealed class TestIPRangeProvider : IIPRangeProvider
	{
		public Dictionary<string, IPNetwork[]?> Ranges { get; } = new(StringComparer.Ordinal);

		public IPNetwork[]? GetIPRanges(string rangeName) => Ranges.GetValueOrDefault(rangeName);
	}
}
