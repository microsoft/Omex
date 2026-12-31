// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests.Filters;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Filters;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ParentFilterTests
{
	private const string TestFeatureName = "TestFeature";
	private const string ParentFeatureName = "ParentFeature";
	private readonly RecordingLogger<ParentFilter> m_logger = new();
	private readonly TestFeatureManager m_extendedFeatureManager = new();
	private readonly FeatureFilterEvaluationContext m_context;

	public ParentFilterTests()
	{
		m_context = new()
		{
			FeatureName = TestFeatureName,
			Parameters = new ConfigurationBuilder().Build(),
		};
	}

	#region EvaluateAsync

	[TestMethod]
	public async Task EvaluateAsync_WhenExtendedFeatureManagerCannotBeResolved_ReturnsFalse()
	{
		// ARRANGE
		using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", ParentFeatureName },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		VerifyErrorLogging();
		Assert.IsEmpty(m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenFeatureNameIsNull_ReturnsFalse()
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", null },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		Assert.IsEmpty(m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("   ")]
	[DataRow("\t")]
	[DataRow("\n")]
	public async Task EvaluateAsync_WhenFeatureNameIsEmptyOrWhiteSpace_ReturnsFalse(string featureNameValue)
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", featureNameValue },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		Assert.IsEmpty(m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenParentFeatureIsEnabled_ReturnsTrue()
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", ParentFeatureName },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		m_extendedFeatureManager.FeatureResults[ParentFeatureName] = Task.FromResult(true);

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsTrue(result);
		CollectionAssert.AreEqual(new[] { ParentFeatureName }, m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenParentFeatureIsDisabled_ReturnsFalse()
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", ParentFeatureName },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		m_extendedFeatureManager.FeatureResults[ParentFeatureName] = Task.FromResult(false);

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		CollectionAssert.AreEqual(new[] { ParentFeatureName }, m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenEmptyConfiguration_ReturnsFalse()
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		IConfiguration configuration = new ConfigurationBuilder().Build();
		m_context.Parameters = configuration;

		// ACT
		bool result = await filter.EvaluateAsync(m_context);

		// ASSERT
		Assert.IsFalse(result);
		Assert.IsEmpty(m_extendedFeatureManager.EnabledCalls);
	}

	[TestMethod]
	public async Task EvaluateAsync_WhenParentFeatureThrowsException_ExceptionPropagates()
	{
		// ARRANGE
		using ServiceProvider provider = CreateServiceProvider();
		ParentFilter filter = new(m_logger, provider);

		Dictionary<string, string?> configValues = new()
		{
			{ "Feature", ParentFeatureName },
		};

		IConfiguration configuration = new ConfigurationBuilder()
			.AddInMemoryCollection(configValues)
			.Build();

		m_context.Parameters = configuration;

		m_extendedFeatureManager.FeatureResults[ParentFeatureName] = Task.FromException<bool>(new InvalidOperationException("Test exception"));

		// ACT
		async Task function() => await filter.EvaluateAsync(m_context);

		// ASSERT
		InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(function);
		Assert.AreEqual("Test exception", exception.Message);
		CollectionAssert.AreEqual(new[] { ParentFeatureName }, m_extendedFeatureManager.EnabledCalls);
	}

	#endregion

	private ServiceProvider CreateServiceProvider() =>
		new ServiceCollection().AddSingleton<IExtendedFeatureManager>(m_extendedFeatureManager).BuildServiceProvider();

	private void VerifyErrorLogging() =>
		Assert.AreEqual(1, m_logger.Entries.Count(entry => entry.Level == LogLevel.Error
			&& entry.Message?.Contains("ParentFilter could not resolve the IExtendedFeatureManager object", StringComparison.Ordinal) == true));
}
