// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Omex.Extensions.Abstractions.Activities.Processing;
using Microsoft.Omex.Extensions.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Constants;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class FeatureGatesConsolidatorTests : IDisposable
{
	public TestContext TestContext { get; set; }

	private readonly ActivitySource m_activitySource;
	private readonly TestFeatureGatesService m_featureGatesService = new();
	private readonly HttpContextAccessor m_httpContextAccessor;
	private readonly RecordingLogger<FeatureGatesConsolidator> m_logger = new();
	private readonly FeatureGatesConsolidator m_consolidator;
	private readonly HttpContext m_httpContext;
	private readonly List<Activity> m_capturedActivities;
	private readonly ActivityListener m_activityListener;

	public FeatureGatesConsolidatorTests()
	{
		m_activitySource = new(nameof(FeatureGatesConsolidatorTests));
		m_httpContext = new DefaultHttpContext();
		m_capturedActivities = [];

		m_activityListener = new()
		{
			ShouldListenTo = source => source.Name == nameof(FeatureGatesConsolidatorTests),
			Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
			ActivityStarted = activity => m_capturedActivities.Add(activity),
		};
		ActivitySource.AddActivityListener(m_activityListener);

		m_httpContextAccessor = new() { HttpContext = m_httpContext };

		m_consolidator = new(
			m_activitySource,
			m_featureGatesService,
			m_httpContextAccessor,
			m_logger);
	}

	public void Dispose()
	{
		m_httpContextAccessor.HttpContext = null;
		m_activityListener.Dispose();
		m_activitySource.Dispose();
	}

	#region GetFeatureGatesAsync

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenHttpContextIsNull_ThrowsInvalidOperationException()
	{
		// ARRANGE
		m_httpContextAccessor.HttpContext = null;
		Dictionary<string, string> filters = new() { { "test", "value" } };

		// ACT
		async Task function() => await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		InvalidOperationException exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(function);
		Assert.AreEqual("HttpContext is null. Ensure IHttpContextAccessor is properly configured.", exception.Message);
	}

	[TestMethod]
	[DoNotParallelize]
	public async Task GetFeatureGatesAsync_WithEmptyExperimentalFeatures_ReturnsOnlyBasicFeatures()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true }, { "Feature2", false } };
		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = new Dictionary<string, object>();

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(2, result);
		Assert.IsTrue((bool)result["Feature1"]);
		Assert.IsFalse((bool)result["Feature2"]);
		VerifyLoggerCalled(LogLevel.Information, "Successfully retrieved feature gates: 'Feature1=True;Feature2=False'.");
		VerifyLoggerCalled(LogLevel.Warning, "Experimental features returned no results");
		VerifyActivityMetadata("No applicable experiments.");
	}

	[TestMethod]
	[DoNotParallelize]
	public async Task GetFeatureGatesAsync_WithExperimentalFeatures_MergesWithBasicFeatures()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true }, { "Feature2", false } };
		Dictionary<string, object> experimentalFeatures = new() { { "Feature2", true }, { "Feature3", "experimental" } };
		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(3, result);
		Assert.IsTrue((bool)result["Feature1"]);
		Assert.IsTrue((bool)result["Feature2"]); // Experimental overrides basic.
		Assert.AreEqual("experimental", result["Feature3"]);
		VerifyLoggerCalled(LogLevel.Information, "Successfully retrieved feature gates: 'Feature1=True;Feature2=True;Feature3=experimental'.");
		VerifyLoggerCalled(LogLevel.Information, "Retrieved experimental features: 'Feature2=True;Feature3=experimental'.");
		VerifyActivityMetadata("Feature2=True;Feature3=experimental");
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WithCancellationToken_PassesTokenToService()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true } };
		Dictionary<string, object> experimentalFeatures = new() { { "Exp1", "value1" } };
		using CancellationTokenSource cts = new();

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: cts.Token);

		// ASSERT
		Assert.HasCount(2, result);
		Assert.HasCount(1, m_featureGatesService.ExperimentalCalls);
		Assert.AreSame(filters, m_featureGatesService.ExperimentalCalls[0].Filters);
		Assert.AreEqual(cts.Token, m_featureGatesService.ExperimentalCalls[0].CancellationToken);
	}

	[TestMethod]
	[DoNotParallelize]
	public async Task GetFeatureGatesAsync_WithHeaderPrefixAndDefaultPlatform_SetsActivitySubType()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true } };
		Dictionary<string, object> experimentalFeatures = new() { { "Exp1", "value1" } };
		const string headerPrefix = "X-Test-";
		const string defaultPlatform = "TestPlatform";

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, headerPrefix, defaultPlatform, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(2, result);
		Assert.HasCount(1, m_capturedActivities);
		Activity activity = m_capturedActivities[0];
		Assert.AreEqual(FeatureManagementActivityNames.FeatureGatesConsolidator.GetExperimentalFeaturesAsync, activity.OperationName);
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenCalled_LogsFiltersCorrectly()
	{
		// ARRANGE
		Dictionary<string, string> filters = new()
		{
			{ "userId", "user123" },
			{ "market", "US" },
			{ "version", "2" },
		};
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true } };
		Dictionary<string, object> experimentalFeatures = new() { { "Exp1", "value1" } };

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(2, result);
		VerifyLoggerCalled(LogLevel.Information, "Requesting experimental features with filters:");
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WhenExperimentalFeatureOverridesBasicFeature_ExperimentalTakesPrecedence()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new()
		{
			{ "Feature1", false },
			{ "Feature2", "basic" },
			{ "Feature3", "123" },
		};
		Dictionary<string, object> experimentalFeatures = new()
		{
			{ "Feature1", true },           // Override Boolean
			{ "Feature2", "experimental" }, // Override string
			{ "Feature3", 456 },            // Override number
		};

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(3, result);
		Assert.IsTrue((bool)result["Feature1"]);
		Assert.AreEqual("experimental", result["Feature2"]);
		Assert.AreEqual(456, result["Feature3"]);
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WithEmptyFilters_StillCallsExperimentalFeatures()
	{
		// ARRANGE
		Dictionary<string, string> filters = new();
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true } };
		Dictionary<string, object> experimentalFeatures = new() { { "Exp1", "value1" } };

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(2, result);
		Assert.HasCount(1, m_featureGatesService.ExperimentalCalls);
		Assert.AreSame(filters, m_featureGatesService.ExperimentalCalls[0].Filters);
	}

	[TestMethod]
	[DoNotParallelize]
	public async Task GetFeatureGatesAsync_WhenCalled_ActivityIsMarkedAsSuccess()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new() { { "Feature1", true } };
		Dictionary<string, object> experimentalFeatures = new() { { "Exp1", "value1" } };

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(1, m_capturedActivities);
		Activity activity = m_capturedActivities[0];
		string? activityResult = activity.Tags.FirstOrDefault(tag => string.Equals(tag.Key, ActivityTagKeys.Result, StringComparison.Ordinal)).Value;
		Assert.AreEqual("Success", activityResult);
	}

	[TestMethod]
	public async Task GetFeatureGatesAsync_WithLargeNumberOfFeatures_HandlesCorrectly()
	{
		// ARRANGE
		Dictionary<string, string> filters = new() { { "filter1", "value1" } };
		Dictionary<string, object> basicFeatures = new();
		Dictionary<string, object> experimentalFeatures = new();

		// Add many features.
		for (int i = 0; i < 100; i++)
		{
			basicFeatures[$"BasicFeature{i}"] = i % 2 == 0;
			experimentalFeatures[$"ExpFeature{i}"] = $"value{i}";
		}

		m_featureGatesService.BasicFeatures = basicFeatures;
		m_featureGatesService.ExperimentalFeatures = experimentalFeatures;

		// ACT
		IDictionary<string, object> result = await m_consolidator.GetFeatureGatesAsync(filters, cancellationToken: TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.HasCount(200, result);
	}

	#endregion

	private void VerifyLoggerCalled(LogLevel logLevel, string expectedMessage) =>
		Assert.IsTrue(m_logger.Entries.Any(entry => entry.Level == logLevel
			&& entry.Message?.Contains(expectedMessage, StringComparison.Ordinal) == true), $"Missing {logLevel} log containing '{expectedMessage}'.");

	private void VerifyActivityMetadata(string expectedMetadata)
	{
		Assert.IsGreaterThan(0, m_capturedActivities.Count, "No activities were captured.");
		Activity activity = m_capturedActivities.Last();
		string? metadata = activity.Tags.FirstOrDefault(tag => string.Equals(tag.Key, ActivityTagKeys.Metadata, StringComparison.Ordinal)).Value;
		Assert.AreEqual(expectedMetadata, metadata);
	}

	private sealed class TestFeatureGatesService : IFeatureGatesService
	{
		public IDictionary<string, object> BasicFeatures { get; set; } = new Dictionary<string, object>();

		public IDictionary<string, object> ExperimentalFeatures { get; set; } = new Dictionary<string, object>();

		public List<(IDictionary<string, string> Filters, CancellationToken CancellationToken)> ExperimentalCalls { get; } = [];

		public Task<IDictionary<string, object>> GetFeatureGatesAsync() => Task.FromResult(BasicFeatures);

		public Task<IDictionary<string, object>> GetExperimentalFeaturesAsync(IDictionary<string, string> filters, CancellationToken cancellationToken)
		{
			ExperimentalCalls.Add((filters, cancellationToken));
			return Task.FromResult(ExperimentalFeatures);
		}

		public Task<FeatureGateResult> GetExperimentFeatureValueAsync(string featureGate, IDictionary<string, string> filters, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<bool> IsFeatureGateApplicableAsync(string featureGate) => throw new NotSupportedException();

		public Task<bool> IsExperimentApplicableAsync(string featureGate, IDictionary<string, string> filters, CancellationToken cancellationToken) =>
			throw new NotSupportedException();
	}
}
