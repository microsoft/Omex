// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System.Fabric;
using Microsoft.Omex.Extensions.Hosting.Services;
using Microsoft.ServiceFabric.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ServiceFabric.Mocks;

namespace Microsoft.Omex.Extensions.Hosting.Services.UnitTests
{
	[TestClass]
	public class OmexStateManagerTests
	{
		[TestMethod]
		public void Constructor_InitializesPropertiesCorrectly()
		{
			// Arrange
			IReliableStateManager reliableStateManager = new MockReliableStateManager();
			ReplicaRole role = ReplicaRole.Primary;

			// Act
			OmexStateManager stateManager = new OmexStateManager(reliableStateManager, role);

			// Assert
			Assert.AreSame(reliableStateManager, stateManager.State);
			Assert.IsTrue(stateManager.IsReadable);
			Assert.IsTrue(stateManager.IsWritable);
		}

		[TestMethod]
		public void OmexStateManager_ReadableState_BehavesAsExpected()
		{
			// Arrange
			IReliableStateManager reliableStateManager = new MockReliableStateManager();

			OmexStateManager primaryStateManager = new OmexStateManager(reliableStateManager, ReplicaRole.Primary);
			OmexStateManager secondaryStateManager = new OmexStateManager(reliableStateManager, ReplicaRole.ActiveSecondary);
			OmexStateManager idleStateManager = new OmexStateManager(reliableStateManager, ReplicaRole.IdleSecondary);

			// Assert
			Assert.IsTrue(primaryStateManager.IsReadable);
			Assert.IsTrue(secondaryStateManager.IsReadable);
			Assert.IsFalse(idleStateManager.IsReadable);
		}

		[TestMethod]
		public void OmexStateManager_WritableState_BehavesAsExpected()
		{
			// Arrange
			IReliableStateManager reliableStateManager = new MockReliableStateManager();

			OmexStateManager primaryStateManager = new OmexStateManager(reliableStateManager, ReplicaRole.Primary);
			OmexStateManager secondaryStateManager = new OmexStateManager(reliableStateManager, ReplicaRole.ActiveSecondary);

			// Assert
			Assert.IsTrue(primaryStateManager.IsWritable);
			Assert.IsFalse(secondaryStateManager.IsWritable);
		}
	}
}
