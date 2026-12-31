// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Omex.Extensions.Diagnostics.HealthChecks.UnitTests.Composables;
using Microsoft.Omex.Extensions.Hosting.Certificates;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.Omex.Extensions.Diagnostics.HealthChecks.UnitTests
{

	[TestClass]
	public class CertificatesValidityHealthCheckTests
	{
		private readonly ILogger<CertificatesValidityHealthCheck> m_logger = new NullLogger<CertificatesValidityHealthCheck>();
		private readonly HealthCheckParameters m_parameters = new();
		private const string CertSubjectName = "TestSubjectName";

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenCertificatesListIsEmpty()
		{
			HealthCheckResult result = await CheckHealthAsync(certificate: null, configureCertificateName: false);

			Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
		}

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnHealthy_WhenCertificateIsValid()
		{
			using X509Certificate2 certificate = CreateCert(CertSubjectName);
			HealthCheckResult result = await CheckHealthAsync(certificate);

			Assert.AreEqual(HealthStatus.Healthy, result.Status);
		}

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenCertificateNoLongerValid()
		{
			using X509Certificate2 certificate = CreateCert(CertSubjectName, notAfter: DateTime.Now.AddDays(-1));
			HealthCheckResult result = await CheckHealthAsync(certificate);

			Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
		}

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenCertificateNotYetValid()
		{
			using X509Certificate2 certificate = CreateCert(CertSubjectName, notBefore: DateTime.Now.AddDays(1));
			HealthCheckResult result = await CheckHealthAsync(certificate);

			Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
		}

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenCertificateDoesNotHavePrivateKey()
		{
			using X509Certificate2 certificate = CreateCert(CertSubjectName);
#if NET9_0_OR_GREATER
			using X509Certificate2 certWithoutPrivateKey = X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));
#else
			using X509Certificate2 certWithoutPrivateKey = new(certificate.Export(X509ContentType.Cert));
#endif

			HealthCheckResult result = await CheckHealthAsync(certWithoutPrivateKey);

			Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
		}

		[TestMethod]
		public async Task CheckHealthAsync_ShouldReturnUnhealthy_WhenCertificateNotExists()
		{
			HealthCheckResult result = await CheckHealthAsync(certificate: null);

			Assert.AreEqual(HealthStatus.Unhealthy, result.Status);
		}

		private async Task<HealthCheckResult> CheckHealthAsync(X509Certificate2? certificate, bool configureCertificateName = true)
		{
			CertificatesValidityHealthCheckOptions options = new();
			if (configureCertificateName)
			{
				options.CertificateCommonNames.Add(CertSubjectName);
			}

			CertificatesValidityHealthCheck healthCheck = new(
				m_parameters,
				Options.Create(options),
				m_logger,
				new FixedCertificateReader(certificate));

			using CancellationTokenSource cancellation = new();
			return await healthCheck.CheckHealthAsync(HealthCheckTestHelpers.GetHealthCheckContext(healthCheck), cancellation.Token);
		}

		private static X509Certificate2 CreateCert(string commonName, DateTimeOffset? notBefore = null, DateTimeOffset? notAfter = null) =>
			new CertificateRequest($"cn={commonName}", ECDsa.Create(), HashAlgorithmName.SHA256)
				.CreateSelfSigned(
					notBefore.GetValueOrDefault(DateTimeOffset.Now.Date.AddYears(-1)),
					notAfter.GetValueOrDefault(DateTimeOffset.Now.Date.AddYears(1)));

		private sealed class FixedCertificateReader(X509Certificate2? certificate) : ICertificateReader
		{
			public X509Certificate2? GetCertificateByCommonName(string commonName, bool refreshCache, StoreName storeName) =>
				string.Equals(commonName, CertSubjectName, StringComparison.Ordinal) ? certificate : null;

			public IEnumerable<X509Certificate2> GetCertificatesByCommonName(string commonName, bool refreshCache, StoreName storeName) =>
				throw new NotSupportedException();

			public X509Certificate2? GetCertificateByThumbprint(string thumbprint, bool refreshCache, StoreName storeName) =>
				throw new NotSupportedException();
		}
	}
}
