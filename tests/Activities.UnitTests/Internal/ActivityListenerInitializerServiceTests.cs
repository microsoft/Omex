// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Omex.Extensions.Abstractions.Activities.Processing;
using Microsoft.Omex.Extensions.Testing.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Activities.UnitTests
{
	[TestClass]
	public class ActivityListenerInitializerServiceTests
	{
		[TestMethod]
		public async Task ActivityListeners_ControlsActivityCreation()
		{
			RecordingObserver observer = new();

			using OptionsMonitor<OmexActivityListenerOptions> optionsMonitor = DefaultActivityListenerConfiguratorTests.CreateOptionsMonitor();
			OmexActivityListenerOptions options = optionsMonitor.CurrentValue;

			options.ShouldListenTo = true;
			options.Sample = ActivitySamplingResult.AllDataAndRecorded;
			options.SampleUsingParentId = ActivitySamplingResult.AllDataAndRecorded;

			ActivityListenerInitializerService service = new(
				[observer],
				[observer],
				new DefaultActivityListenerConfigurator(optionsMonitor));

			ActivitySource source = new(nameof(ActivityListeners_ControlsActivityCreation));

			Assert.IsNull(source.StartActivity("ActivityBeforeStart"));

			await service.StartAsync(CancellationToken.None);

			AssertActivityReporting(source.StartActivity("ActivityDuringRun"), observer);

			options.Sample = ActivitySamplingResult.None;

			Assert.IsNull(source.StartActivity("ActivityWhenConfigDisabled"));

			options.Sample = ActivitySamplingResult.AllDataAndRecorded;

			AssertActivityReporting(source.StartActivity("ActivityWhenConfigEnable"), observer);

			// check that Activity from Diagnostic listener also captured
			using (DiagnosticListener listener = new(nameof(ActivityListeners_ControlsActivityCreation)))
			{
				using Activity activity = new("DiagnosticsListenerActivity");

				listener.StartActivity(activity, null);
				Assert.AreEqual(1, observer.Starts.Count(call => call == (activity, null)));

				listener.StopActivity(activity, null);
				Assert.AreEqual(1, observer.Stops.Count(call => call == (activity, null)));
			}

			await service.StopAsync(CancellationToken.None);

			Assert.IsNull(source.StartActivity("ActivityAfterStop"));
		}

		private static void AssertActivityReporting(Activity? activity, RecordingObserver observer)
		{
			NullableAssert.IsNotNull(activity);
			Assert.AreEqual(1, observer.Starts.Count(call => call == (activity, null)));

			activity.Dispose();

			Assert.AreEqual(1, observer.Stops.Count(call => call == (activity, null)));
		}

		private sealed class RecordingObserver : IActivityStartObserver, IActivityStopObserver
		{
			public ConcurrentQueue<(Activity Activity, object? Payload)> Starts { get; } = new();
			public ConcurrentQueue<(Activity Activity, object? Payload)> Stops { get; } = new();

			public void OnStart(Activity activity, object? payload) => Starts.Enqueue((activity, payload));

			public void OnStop(Activity activity, object? payload) => Stops.Enqueue((activity, payload));
		}
	}
}
