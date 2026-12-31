// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Net;
using Microsoft.Omex.Extensions.Abstractions.ExecutionContext;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests
{
	internal sealed class TestExecutionContext(string machineId = "", string buildVersion = "") : IExecutionContext
	{
		public int MachineIdReadCount { get; private set; }

		public int BuildVersionReadCount { get; private set; }

		public string MachineId
		{
			get
			{
				MachineIdReadCount++;
				return machineId;
			}
		}

		public string BuildVersion
		{
			get
			{
				BuildVersionReadCount++;
				return buildVersion;
			}
		}

		public string DeploymentSlice => string.Empty;

		public string EnvironmentName => string.Empty;

		public bool IsCanary => false;

		public bool IsPrivateDeployment => false;

		public string Cluster => string.Empty;

		public IPAddress ClusterIpAddress => IPAddress.None;

		public string ApplicationName => string.Empty;

		public string NodeName => string.Empty;

		public string RegionName => string.Empty;

		public string RegionShortName => string.Empty;

		public string ServiceName => string.Empty;
	}
}
