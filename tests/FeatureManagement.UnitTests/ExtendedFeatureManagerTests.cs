// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

extern alias SystemLinqAsync;

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Omex.Extensions.FeatureManagement;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ExtendedFeatureManagerTests
{
	public TestContext TestContext { get; set; }

	private readonly TestFeatureManager m_featureManager = new();
	private readonly ExtendedFeatureManager m_extendedFeatureManager;
	private static readonly string[] s_expected = ["feature1", "feature2", "feature3"];

	public ExtendedFeatureManagerTests()
	{
		FeatureOverrideSettings settings = new()
		{
			Disabled = ["DisabledFeature1", "DisabledFeature2"],
			Enabled = ["EnabledFeature1", "EnabledFeature2"],
		};
		m_extendedFeatureManager = new(
			m_featureManager,
			NullLogger<ExtendedFeatureManager>.Instance,
			new FixedFeatureOverrideOptions(settings));
	}

	#region GetOverride

	[TestMethod]
	[DataRow("")]
	[DataRow(" ")]
	public void GetOverride_WithEmptyOrWhitespaceFeatureName_ThrowsArgumentException(string featureName)
	{
		// ARRANGE
		bool? action() => m_extendedFeatureManager.GetOverride(featureName);

		// ASSERT
		ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => action());
		Assert.Contains("feature", exception.Message);
	}

	[TestMethod]
	[DataRow("EnabledFeature1")]
	[DataRow("enabledfeature2")] // Case-insensitive
	public void GetOverride_WhenFeatureInOverrideEnabled_ReturnsTrue(string featureName)
	{
		// ARRANGE
		// Uses settings initialized in constructor.

		// ACT
		bool? result = m_extendedFeatureManager.GetOverride(featureName);

		// ASSERT
		Assert.IsTrue(result.HasValue);
		Assert.IsTrue(result.Value);
	}

	[TestMethod]
	[DataRow("DisabledFeature1")]
	[DataRow("disabledfeature2")] // Case-insensitive
	public void GetOverride_WhenFeatureInOverrideDisabled_ReturnsFalse(string featureName)
	{
		// ARRANGE
		// Uses settings initialized in constructor.

		// ACT
		bool? result = m_extendedFeatureManager.GetOverride(featureName);

		// ASSERT
		Assert.IsTrue(result.HasValue);
		Assert.IsFalse(result.Value);
	}

	[TestMethod]
	public void GetOverride_WhenFeatureNotInAnyOverride_ReturnsNull()
	{
		// ARRANGE
		const string featureName = "NoOverrideFeature";

		// ACT
		bool? result = m_extendedFeatureManager.GetOverride(featureName);

		// ASSERT
		Assert.IsNull(result);
	}

	#endregion

	#region GetFeatureNamesAsync

	[TestMethod]
	public async Task GetFeatureNamesAsync_WhenCalled_DelegatesCallToFeatureManager()
	{
		// ARRANGE
		IAsyncEnumerable<string> expectedNames = AsyncEnumerable.ToAsyncEnumerable(s_expected);
		m_featureManager.FeatureNames = expectedNames;

		// ACT
		IAsyncEnumerable<string> result = m_extendedFeatureManager.GetFeatureNamesAsync();
		List<string> resultList = await AsyncEnumerable.ToListAsync(result, TestContext.CancellationTokenSource.Token);

		// ASSERT
		Assert.AreEqual(1, m_featureManager.FeatureNamesCallCount);
		CollectionAssert.AreEqual(await AsyncEnumerable.ToListAsync(expectedNames, TestContext.CancellationTokenSource.Token), resultList);
	}

	#endregion

	#region IsEnabledAsync

	[TestMethod]
	[DataRow("")]
	[DataRow(" ")]
	public async Task IsEnabledAsync_WithEmptyOrWhitespaceFeatureName_ThrowsArgumentException(string featureName)
	{
		// ARRANGE
		async Task action() => await m_extendedFeatureManager.IsEnabledAsync(featureName);

		// ASSERT
		ArgumentException exception = await Assert.ThrowsExactlyAsync<ArgumentException>(action);
		Assert.Contains("feature", exception.Message);
	}

	[TestMethod]
	[DataRow(true)]
	[DataRow(false)]
	public async Task IsEnabledAsync_WhenNoOverrideExists_DelegatesCallToFeatureManager(bool featureManagerResult)
	{
		// ARRANGE
		const string featureName = "TestFeature";
		m_featureManager.FeatureResults[featureName] = Task.FromResult(featureManagerResult);

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName);

		// ASSERT
		Assert.AreEqual(featureManagerResult, result);
		CollectionAssert.AreEqual(new[] { featureName }, m_featureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task IsEnabledAsync_WhenFeatureInOverrideEnabled_ReturnsTrue()
	{
		// ARRANGE
		const string featureName = "EnabledFeature1";

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName);

		// ASSERT
		Assert.IsTrue(result);
		Assert.IsEmpty(m_featureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task IsEnabledAsync_WhenFeatureInOverrideDisabled_ReturnsFalse()
	{
		// ARRANGE
		const string featureName = "DisabledFeature1";

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName);

		// ASSERT
		Assert.IsFalse(result);
		Assert.IsEmpty(m_featureManager.EnabledCalls);
	}

	#endregion

	#region GetFeatureNamesAsync<TContext>

	[TestMethod]
	[DataRow("")]
	[DataRow(" ")]
	public async Task IsEnabledAsyncWithContext_WithEmptyOrWhitespaceFeatureName_ThrowsArgumentException(string featureName)
	{
		// ARRANGE
		const int context = 0;
		async Task action() => await m_extendedFeatureManager.IsEnabledAsync(featureName, context);

		// ASSERT
		ArgumentException exception = await Assert.ThrowsExactlyAsync<ArgumentException>(action);
		Assert.Contains("feature", exception.Message);
	}

	[TestMethod]
	[DataRow(true)]
	[DataRow(false)]
	public async Task IsEnabledAsyncWithContext_WhenNoOverrideExists_DelegatesCallToFeatureManager(bool featureManagerResult)
	{
		// ARRANGE
		const string featureName = "TestFeature";
		const int context = 0;
		m_featureManager.ContextualResults[(featureName, typeof(int), context)] = featureManagerResult;

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName, context);

		// ASSERT
		Assert.AreEqual(featureManagerResult, result);
		CollectionAssert.AreEqual(new[] { (featureName, typeof(int), (object?)context) }, m_featureManager.ContextualCalls);
	}

	[TestMethod]
	public async Task IsEnabledAsyncWithContext_WhenFeatureInOverrideEnabled_ReturnsTrue()
	{
		// ARRANGE
		const string featureName = "EnabledFeature1";
		const int context = 0;

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName, context);

		// ASSERT
		Assert.IsTrue(result);
		Assert.IsEmpty(m_featureManager.ContextualCalls);
	}

	[TestMethod]
	public async Task IsEnabledAsyncWithContext_WhenFeatureInOverrideDisabled_ReturnsFalse()
	{
		// ARRANGE
		const string featureName = "DisabledFeature1";
		const int context = 0;

		// ACT
		bool result = await m_extendedFeatureManager.IsEnabledAsync(featureName, context);

		// ASSERT
		Assert.IsFalse(result);
		Assert.IsEmpty(m_featureManager.ContextualCalls);
	}

	#endregion
}
