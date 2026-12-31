// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Linq;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Omex.Extensions.Diagnostics.HealthChecks.UnitTests
{
	public static class HealthCheckContextHelper
	{
		public static HealthCheckContext CreateCheckContext() =>
			new()
			{
				Registration = new HealthCheckRegistration(
					"TestName",
					Composables.HealthCheckTestHelpers.CreateFixedHealthCheck(HealthStatus.Healthy),
					HealthStatus.Unhealthy,
					Enumerable.Empty<string>())
			};
	}
}
