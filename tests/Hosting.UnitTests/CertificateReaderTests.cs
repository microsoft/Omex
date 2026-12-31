// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Omex.Extensions.Hosting.Certificates;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Hosting.UnitTests
{
	[TestClass]
	public class CertificateReaderTests
	{
		[TestMethod]
		public void GetCertificatesByCommonName_ReturnsCerts()
		{
			string commonName = "testName";
			StoreName storeName = StoreName.TrustedPeople;
			X509Certificate2[] expected = new[]
			{
				CreateCert(commonName),
				CreateCert(commonName, notAfter: DateTimeOffset.Now.AddDays(-1)) // expired
			};

			(ICertificateReader reader, TestCertificateStore store) = CreateReader(
					storeName,
					CreateCert("nontestName"),
					expected[0],
					CreateCert("dummyCert"),
					expected[1],
					CreateCert("anotherDummyCert")
				);

			X509Certificate2[] actualFirstCall = reader.GetCertificatesByCommonName(commonName, storeName: storeName).ToArray();
			CollectionAssert.AreEquivalent(expected, actualFirstCall, "First call to GetCertificatesByCommonName returned wrong data");
			Assert.AreEqual(1, store.CallCount, "Certificate store should be called once to get certificates");

			X509Certificate2[] actualSecondCall = reader.GetCertificatesByCommonName(commonName, storeName: storeName).ToArray();
			CollectionAssert.AreEquivalent(expected, actualSecondCall, "Second call to GetCertificatesByCommonName returned wrong data");
			Assert.AreEqual(1, store.CallCount, "Certificate store should not be called when certificates are taken from cache");

			X509Certificate2[] actualNoCacheCall = reader.GetCertificatesByCommonName(commonName, refreshCache: true, storeName: storeName).ToArray();
			CollectionAssert.AreEquivalent(expected, actualNoCacheCall, "Call of GetCertificatesByCommonName (without cache) returned wrong data");
			Assert.AreEqual(2, store.CallCount, "Certificate store should be called again when the cache is not used");

			bool hasAnyCerts = reader.GetCertificatesByCommonName("missingName", storeName: storeName).Any();
			Assert.IsFalse(hasAnyCerts, "GetCertificatesByCommonName should return empty sequence when certificate not found");
		}

		[TestMethod]
		public void GetCertificatesByCommonName_WhenCertificatesNotFound_ReturnEmptySequence()
		{
			(ICertificateReader reader, _) = CreateReader();

			bool hasAnyCerts = reader.GetCertificatesByCommonName("SomeName").Any();
			Assert.IsFalse(hasAnyCerts, "GetCertificatesByCommonName should return empty sequence when there are no certificates");
		}

		[TestMethod]
		public void GetCertificateByCommonName_WhenCertificatesNotFound_ReturnEmptySequence()
		{
			(ICertificateReader reader, _) = CreateReader();

			X509Certificate2? result = reader.GetCertificateByCommonName("certName");
			Assert.IsNull(result, "GetCertificateByCommonName should return null when there are no certificates");
		}

		[TestMethod]
		public void GetCertificateByCommonName_WhenOthersNotValid_ReturnsTheMostSuitableCerts()
		{
			string commonName = "myCert";
			StoreName storeName = StoreName.CertificateAuthority;
			X509Certificate2 expected = CreateCert(commonName);

			(ICertificateReader reader, _) = CreateReader(
					storeName,
					CreateCert(commonName, notBefore: DateTimeOffset.Now.AddDays(1)), // not active yet
					CreateCert("dummyCert"),
					expected,
					CreateCert(commonName, notAfter: DateTimeOffset.Now.AddDays(-1)) // expired
				);

			X509Certificate2? actual = reader.GetCertificateByCommonName(commonName, storeName: storeName);
			Assert.AreEqual(expected, actual, "Wrong certificate selected");
		}

		[TestMethod]
		public void GetCertificateByCommonName_WhenOthersExpireEarlier_ReturnsTheMostSuitableCerts()
		{
			string commonName = "myCert";
			StoreName storeName = StoreName.CertificateAuthority;
			X509Certificate2 expected = CreateCert(commonName);

			(ICertificateReader reader, _) = CreateReader(
					storeName,
					CreateCert(commonName, notAfter: expected.NotAfter.AddDays(-1)), // will expire earlier
					expected,
					CreateCert("anotherDummyCert")
				);

			X509Certificate2? actual = reader.GetCertificateByCommonName(commonName, storeName: storeName);
			Assert.AreEqual(expected, actual, "Wrong certificate selected");
		}

		[TestMethod]
		[Obsolete("To test method that marked as obsolete")]
		public void GetCertificateByThumbprint_ReturnsCerts()
		{
			StoreName storeName = StoreName.CertificateAuthority;
			X509Certificate2 expected = CreateCert("someName");

			(ICertificateReader reader, TestCertificateStore store) = CreateReader(
					storeName,
					CreateCert("dummyCert"),
					expected,
					CreateCert("anotherDummyCert")
				);

			X509Certificate2? actualFirstCall = reader.GetCertificateByThumbprint(expected.Thumbprint, storeName: storeName);
			Assert.AreEqual(expected, actualFirstCall, "First call to GetCertificateByThumbprint returned wrong data");
			Assert.AreEqual(1, store.CallCount, "Certificate store should be called once to get certificates");

			X509Certificate2? actualSecondCall = reader.GetCertificateByThumbprint(expected.Thumbprint, storeName: storeName);
			Assert.AreEqual(expected, actualSecondCall, "Second call to GetCertificateByThumbprint returned wrong data");
			Assert.AreEqual(1, store.CallCount, "Certificate store should not be called when certificates are taken from cache");

			X509Certificate2? actualNoCacheCall = reader.GetCertificateByThumbprint(expected.Thumbprint, refreshCache: true, storeName: storeName);
			Assert.AreEqual(expected, actualNoCacheCall, "Call of GetCertificateByThumbprint (without cache) returned wrong data");
			Assert.AreEqual(2, store.CallCount, "Certificate store should be called again when the cache is not used");

			X509Certificate2? missingCert = reader.GetCertificateByThumbprint(expected.Thumbprint + "9", storeName: storeName);
			Assert.IsNull(missingCert, "GetCertificateByThumbprint should return null when certificate not found");
		}

		[TestMethod]
		[Obsolete("To test method that marked as obsolete")]
		public void GetCertificateByThumbprint_WhenCertificatesNotFound_ReturnEmptySequence()
		{
			X509Certificate2 missingCert = CreateCert("missingName");
			(ICertificateReader reader, _) = CreateReader();

			X509Certificate2? result = reader.GetCertificateByThumbprint(missingCert.Thumbprint);
			Assert.IsNull(result, "GetCertificateByThumbprint should return null when there are no certificates");
		}

		private static X509Certificate2 CreateCert(string commonName, DateTimeOffset? notBefore = null, DateTimeOffset? notAfter = null) =>
			new CertificateRequest($"cn={commonName}", ECDsa.Create(), HashAlgorithmName.SHA256)
				.CreateSelfSigned(
					notBefore.GetValueOrDefault(DateTimeOffset.Now.Date.AddYears(-1)),
					notAfter.GetValueOrDefault(DateTimeOffset.Now.Date.AddYears(1)));

		private static (ICertificateReader reader, TestCertificateStore store) CreateReader(
			StoreName storeName = StoreName.My,
			params X509Certificate2[] certificates)
		{
			TestCertificateStore store = new(storeName, certificates);
			return (new CertificateReader(store), store);
		}

		private sealed class TestCertificateStore(StoreName expectedStoreName, X509Certificate2[] certificates) : ICertificateStore
		{
			public int CallCount { get; private set; }

			public IEnumerable<CertificateInformation> GetAllCertificates(StoreName storeName, StoreLocation storeLocation)
			{
				Assert.AreEqual(expectedStoreName, storeName);
				Assert.AreEqual(StoreLocation.LocalMachine, storeLocation);
				CallCount++;
				return certificates.Select(cert => new CertificateInformation(cert));
			}
		}
	}
}
