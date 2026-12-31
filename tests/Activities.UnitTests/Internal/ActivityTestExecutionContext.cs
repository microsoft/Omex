// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Net;
using Microsoft.Omex.Extensions.Abstractions.ExecutionContext;

namespace Microsoft.Omex.Extensions.Activities.UnitTests
{
	internal sealed class ActivityTestExecutionContext : IExecutionContext
	{
		public string BuildVersion => "21.1.10514.10818";
		public string DeploymentSlice => "002";
		public string EnvironmentName => string.Empty;
		public bool IsCanary => true;
		public bool IsPrivateDeployment => false;
		public string Cluster => "TestCluster";
		public IPAddress ClusterIpAddress => IPAddress.None;
		public string MachineId => "TestMachineId";
		public string ApplicationName => "TestApplication";
		public string NodeName => "TestNode";
		public string RegionName => "MiddleEarthRegion";
		public string RegionShortName => string.Empty;
		public string ServiceName => "TestService";
	}
}
