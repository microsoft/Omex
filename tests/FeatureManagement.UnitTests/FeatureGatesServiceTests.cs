// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

extern alias SystemLinqAsync;

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Omex.Extensions.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Experimentation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class FeatureGatesServiceTests
{
	public TestContext TestContext { get; set; }

	private readonly ActivitySource m_activitySource = new(nameof(FeatureGatesServiceTests));
	private readonly TestExperimentManager m_experimentManager = new();
	private readonly TestFeatureManager m_featureManager = new();
	private readonly RecordingLogger<FeatureGatesService> m_logger = new();
	private readonly FeatureGatesService m_featureGatesService;

	public FeatureGatesServiceTests()
	{
		m_featureGatesService = new(
			m_activitySource,
			m_experimentManager,
			m_featureManager,
			m_logger);
	}

	#region GetFeatureGatesAsync

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenFeaturesPresent_ReturnsExpectedDictionary()
	{
		// ARRANGE
		List<string> features = ["FE_Test1", "FE_Test2", "Other"];
		m_featureManager.FeatureNames = AsyncEnumerable.ToAsyncEnumerable(features);
		m_featureManager.FeatureResults["FE_Test1"] = Task.FromResult(true);
		m_featureManager.FeatureResults["FE_Test2"] = Task.FromResult(false);

		// ACT
		IDictionary<string, object> result = await m_featureGatesService.GetFeatureGatesAsync();

		// ASSERT
		Assert.HasCount(2, result);
		Assert.IsTrue((bool)result["Test1"]);
		Assert.IsFalse((bool)result["Test2"]);
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenNoFrontendFeatures_ReturnsEmptyDictionary()
	{
		// ARRANGE
		List<string> features = ["Other1", "Other2"];
		m_featureManager.FeatureNames = AsyncEnumerable.ToAsyncEnumerable(features);

		// ACT
		IDictionary<string, object> result = await m_featureGatesService.GetFeatureGatesAsync();

		// ASSERT
		Assert.IsEmpty(result);
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenFeatureAlreadyExistsInMap_DoesNotOverwrite()
	{
		// ARRANGE
		List<string> features = ["FE_Test1", "fe_test1"]; // Different casing
		m_featureManager.FeatureNames = AsyncEnumerable.ToAsyncEnumerable(features);
		m_featureManager.FeatureResults["FE_Test1"] = Task.FromResult(true);
		m_featureManager.FeatureResults["fe_test1"] = Task.FromResult(false);

		// ACT
		IDictionary<string, object> result = await m_featureGatesService.GetFeatureGatesAsync();

		// ASSERT
		Assert.HasCount(1, result);
		Assert.IsTrue((bool)result["Test1"]); // First value wins due to TryAdd.
	}

	#endregion

	#region GetExperimentalFeaturesAsync

	[TestMethod]
	public async Task GetExperimentalFeaturesAsync_WhenCalled_ReturnsFeatureFlags()
	{
		// ARRANGE
		Dictionary<string, object> expectedResponse = new(StringComparer.Ordinal)
		{
			{ "Gate1", true },
			{ "Gate2", "value" },
		};
		m_experimentManager.Flights = expectedResponse;

		Dictionary<string, string> filters = new()
		{
			{ "CustomerId", "12345" },
			{ "Market", "US" },
		};

		// ACT
		IDictionary<string, object> result = await m_featureGatesService.GetExperimentalFeaturesAsync(filters, TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(2, result);
		Assert.IsTrue((bool)result["Gate1"]);
		Assert.AreEqual("value", result["Gate2"]);
	}

	[TestMethod]
	public async Task GetExperimentalFeaturesAsync_WhenCalled_LogsFiltersCorrectly()
	{
		// ARRANGE
		m_experimentManager.Flights = new Dictionary<string, object>();

		Dictionary<string, string> filters = new()
		{
			{ "CustomerId", "12345" },
			{ "Market", "US" },
		};

		// ACT
		await m_featureGatesService.GetExperimentalFeaturesAsync(filters, TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.AreEqual(1, m_logger.Entries.Count(entry => entry.Level == LogLevel.Information
			&& entry.Message?.Contains("CustomerId:12345", StringComparison.Ordinal) == true
			&& entry.Message.Contains("Market:US", StringComparison.Ordinal)));
	}

	#endregion

	#region GetExperimentFeatureValueAsync

	[TestMethod]
	[DataRow("")]
	[DataRow("   ")]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureGateIsEmptyOrWhitespace_ThrowsArgumentException(string featureGate) =>
		// ACT & ASSERT
		await Assert.ThrowsExactlyAsync<ArgumentException>(
			() => m_featureGatesService.GetExperimentFeatureValueAsync(featureGate, new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token));

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureNotPresent_ReturnsFalse()
	{
		// ARRANGE
		m_experimentManager.Flights = new Dictionary<string, object>();

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("   ")]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsEmptyOrWhiteSpace_ReturnsFalse(string featureValue)
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", featureValue } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsTrue_ReturnsTrue()
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", true } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsFalse_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", false } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsTrueString_ReturnsTrue()
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", "true" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsFalseString_ReturnsFalse()
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", "false" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result.InTreatment);
		Assert.IsNull(result.Value);
	}

	[TestMethod]
	public async Task GetExperimentFeatureValueAsync_WhenFeatureValueIsNonBoolString_ReturnsTrueWithValue()
	{
		// ARRANGE
		Dictionary<string, object> featureFlags = new() { { "Gate1", "custom" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		FeatureGateResult result = await m_featureGatesService.GetExperimentFeatureValueAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result.InTreatment);
		Assert.AreEqual("custom", result.Value);
	}

	#endregion

	#region IsFeatureGateApplicableAsync

	[TestMethod]
	[DataRow("")]
	[DataRow("   ")]
	public async Task IsFeatureGateApplicableAsync_WhenFeatureGateIsEmptyOrWhiteSpace_ThrowsArgumentException(string featureGate) =>
		// ACT & ASSERT
		await Assert.ThrowsExactlyAsync<ArgumentException>(
			() => m_featureGatesService.IsFeatureGateApplicableAsync(featureGate));

	[TestMethod]
	public async Task IsFeatureGateApplicableAsync_WhenFeatureEnabled_ReturnsTrue()
	{
		// ARRANGE
		m_featureManager.FeatureResults["FE_Test1"] = Task.FromResult(true);

		// ACT
		bool result = await m_featureGatesService.IsFeatureGateApplicableAsync("FE_Test1");

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsFeatureGateApplicableAsync_WhenFeatureDisabled_ReturnsFalse()
	{
		// ARRANGE
		m_featureManager.FeatureResults["FE_Test1"] = Task.FromResult(false);

		// ACT
		bool result = await m_featureGatesService.IsFeatureGateApplicableAsync("FE_Test1");

		// ASSERT
		Assert.IsFalse(result);
	}

	#endregion

	#region IsExperimentApplicableAsync

	[TestMethod]
	[DataRow("")]
	[DataRow("   ")]
	public async Task IsExperimentApplicableAsync_WhenFeatureGateIsEmpty_ThrowsArgumentException(string featureGate) =>
		// ACT & ASSERT
		await Assert.ThrowsExactlyAsync<ArgumentException>(
			() => m_featureGatesService.IsExperimentApplicableAsync(featureGate, new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token));

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenOverrideExistsTrue_ReturnsTrue()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = true;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
		Assert.AreEqual(0, m_experimentManager.FlightsCallCount);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenOverrideExistsFalse_ReturnsFalse()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = false;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result);
		Assert.AreEqual(0, m_experimentManager.FlightsCallCount);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenNoOverrideAndFeatureNotInExperiment_ChecksFeatureManager()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		m_featureManager.FeatureResults["Gate1"] = Task.FromResult(true);
		m_experimentManager.Flights = new Dictionary<string, object>();

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenNoOverrideAndFeatureValueIsEmpty_ChecksFeatureManager()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		m_featureManager.FeatureResults["Gate1"] = Task.FromResult(true);
		Dictionary<string, object> featureFlags = new() { { "Gate1", string.Empty } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenExperimentValueIsTrue_ReturnsTrue()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		Dictionary<string, object> featureFlags = new() { { "Gate1", "true" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenExperimentValueIsFalse_ReturnsFalse()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		Dictionary<string, object> featureFlags = new() { { "Gate1", "false" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenExperimentValueIsTrueBool_ReturnsTrue()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		Dictionary<string, object> featureFlags = new() { { "Gate1", true } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenExperimentValueIsFalseBool_ReturnsFalse()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		Dictionary<string, object> featureFlags = new() { { "Gate1", false } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenExperimentValueIsNonBool_ReturnsTrue()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		Dictionary<string, object> featureFlags = new() { { "Gate1", "custom" } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task IsExperimentApplicableAsync_WhenNoOverrideAndFeatureValueIsWhitespaceAndFeatureDisabled_ReturnsFalse()
	{
		// ARRANGE
		m_featureManager.Overrides["Gate1"] = null;
		m_featureManager.FeatureResults["Gate1"] = Task.FromResult(false);
		Dictionary<string, object> featureFlags = new() { { "Gate1", "   " } };
		m_experimentManager.Flights = featureFlags;

		// ACT
		bool result = await m_featureGatesService.IsExperimentApplicableAsync("Gate1", new Dictionary<string, string>(), TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.IsFalse(result);
		CollectionAssert.AreEqual(new[] { "Gate1" }, m_featureManager.EnabledCalls);
	}

	#endregion

	private sealed class TestExperimentManager : IExperimentManager
	{
		public IDictionary<string, object> Flights { get; set; } = new Dictionary<string, object>();

		public int FlightsCallCount { get; private set; }

		public Task<IDictionary<string, object>> GetFlightsAsync(IDictionary<string, string> filters, CancellationToken cancellationToken)
		{
			FlightsCallCount++;
			return Task.FromResult(Flights);
		}
	}
}
