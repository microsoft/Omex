// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests.Extensions;

using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FeatureManagement;
using Microsoft.Omex.Extensions.FeatureManagement.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ServiceCollectionExtensionsTests
{
	#region AddOmexFeatureManagement

	[TestMethod]
	public void AddOmexFeatureManagement_WhenCalled_RegistersAllServices()
	{
		// ARRANGE
		IServiceCollection services = new ServiceCollection();
		IConfiguration configuration = new ConfigurationBuilder().Build();

		// ACT
		IServiceCollection result = services.AddOmexFeatureManagement(configuration);

		// ASSERT
		Assert.IsNotNull(result);
		Assert.AreSame(services, result);

		// Verify IFeatureManager is registered (from AddFeatureManagement).
		ServiceDescriptor? featureManagerDescriptor = services.FirstOrDefault(sd =>
			sd.ServiceType == typeof(IFeatureManager));
		Assert.IsNotNull(featureManagerDescriptor);
	}

	#endregion
}
