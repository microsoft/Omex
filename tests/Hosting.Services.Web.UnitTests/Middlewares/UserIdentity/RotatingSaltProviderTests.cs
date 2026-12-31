// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Linq;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Omex.Extensions.Hosting.Services.Web.Middlewares;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Hosting.Services.Web.UnitTests
{
	[TestClass]
	public class RotatingSaltProviderTests
	{
		[TestMethod]
		public void GetSalt_RotatesEarlierThen48Hours()
		{
			DateTimeOffset initialTime = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
			TestClock systemClock = new() { UtcNow = initialTime };

			using ISaltProvider provider = new RotatingSaltProvider(systemClock, new NullLogger<RotatingSaltProvider>());

			byte[] initialSalt = provider.GetSalt().ToArray();

			systemClock.UtcNow = initialTime.AddHours(20);

			CollectionAssert.AreEqual(initialSalt, provider.GetSalt().ToArray());

			systemClock.UtcNow = initialTime.AddHours(47);

			CollectionAssert.AreNotEqual(initialSalt, provider.GetSalt().ToArray());
		}

		[TestMethod]
		public void GetSalt_ReturnsConsistentResult()
		{
			ISaltProvider provider = new RotatingSaltProvider(new SystemClock(), new NullLogger<RotatingSaltProvider>());

			byte[][] salts = Enumerable.Range(0, 12)
				.AsParallel()
				.Select(i => provider.GetSalt().ToArray())
				.ToArray();

			byte[] sample = provider.GetSalt().ToArray();

			foreach (byte[] salt in salts)
			{
				CollectionAssert.AreEqual(sample, salt);
			}
		}

		private sealed class TestClock : ISystemClock
		{
			public DateTimeOffset UtcNow { get; set; }
		}
	}
}
