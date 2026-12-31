// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Activities.UnitTests
{
	[TestClass]
	public class DefaultActivityListenerConfiguratorTests
	{
		[TestMethod]
		[DataRow(true, ActivitySamplingResult.AllData, ActivitySamplingResult.None)]
		[DataRow(false, ActivitySamplingResult.None, ActivitySamplingResult.AllData)]
		public void AddOmexActivitySource_ActivityCreationEnabled(bool shouldListen, ActivitySamplingResult sample, ActivitySamplingResult sampleUsingParent)
		{
			using OptionsMonitor<OmexActivityListenerOptions> optionsMonitor = CreateOptionsMonitor();
			optionsMonitor.CurrentValue.ShouldListenTo = shouldListen;
			optionsMonitor.CurrentValue.Sample = sample;
			optionsMonitor.CurrentValue.SampleUsingParentId = sampleUsingParent;

			IActivityListenerConfigurator configurator = new DefaultActivityListenerConfigurator(optionsMonitor);

			ActivityCreationOptions<ActivityContext> sampleContext = new();
			ActivityCreationOptions<string> sampleUsingParentContext = new();

			Assert.AreEqual(shouldListen, configurator.ShouldListenTo(new ActivitySource("Some")));
			Assert.AreEqual(sample, configurator.Sample(ref sampleContext));
			Assert.AreEqual(sampleUsingParent, configurator.SampleUsingParentId(ref sampleUsingParentContext));
		}

		internal static OptionsMonitor<OmexActivityListenerOptions> CreateOptionsMonitor() =>
			new(new OptionsFactory<OmexActivityListenerOptions>([], []), [], new OptionsCache<OmexActivityListenerOptions>());
	}
}
