// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests.Filters;

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Filters;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ToggleFilterTests
{
	private const string TestFeatureName = "TestFeature";
	private readonly RecordingLogger<ToggleFilter> m_logger = new();
	private readonly ToggleFilter m_filter;
	private readonly FeatureFilterEvaluationContext m_context;
	private readonly FeatureOverrideSettings m_featureOverrideSettings;

	public ToggleFilterTests()
	{
		m_featureOverrideSettings = new();

		m_filter = new(m_logger, new FixedFeatureOverrideOptions(m_featureOverrideSettings));
		m_context = new()
		{
			FeatureName = TestFeatureName,
		};
	}

	#region EvaluateAsync

	[TestMethod]
	public async Task EvaluateAsync_WhenFeatureIsToggledInSettings_ReturnsTrue()
	{
		// ARRANGE
		m_featureOverrideSettings.Toggled = [TestFeatureName];

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenFeatureIsToggledInSettingsWithDifferentCase_ReturnsTrue()
	{
		// ARRANGE
		m_featureOverrideSettings.Toggled = [TestFeatureName.ToUpperInvariant()];

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenNoToggleSourcesAreActive_ReturnsFalse()
	{
		// ARRANGE
		// Default setup with no toggled features.

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenMultipleFeaturesInSettingsArray_FindsCorrectFeature()
	{
		// ARRANGE
		m_featureOverrideSettings.Toggled = ["OtherFeature", TestFeatureName, "AnotherFeature"];

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		VerifyLogging(true);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenEmptySettingsArray_ReturnsFalse()
	{
		// ARRANGE
		m_featureOverrideSettings.Toggled = [];

		// ACT
		bool result = await m_filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyLogging(false);
	}

	#endregion

	private void VerifyLogging(bool expectedIsEnabled) =>
		Assert.AreEqual(1, m_logger.Entries.Count(entry => entry.Level == LogLevel.Information
			&& string.Equals(entry.Message, $"ToggleFilter returning '{expectedIsEnabled}' for '{TestFeatureName}'.", StringComparison.Ordinal)));
}
