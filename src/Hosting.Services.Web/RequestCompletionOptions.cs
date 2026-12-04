// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.Hosting.Services.Web
{
	/// <summary>
	/// Options that control how the web service built by <c>BuildStatelessWebService</c> hands a completed request back to the server
	/// </summary>
	/// <remarks>
	/// Bound from the <see cref="ConfigurationSection"/> configuration section, and can also be set with
	/// <c>services.Configure&lt;RequestCompletionOptions&gt;(...)</c>. Values are read once, when the request pipeline is built.
	/// </remarks>
	public class RequestCompletionOptions
	{
		/// <summary>
		/// Configuration section the options are bound from
		/// </summary>
		public const string ConfigurationSection = "OmexRequestCompletion";

		/// <summary>
		/// When <c>true</c>, adds an outermost middleware that forces a thread pool hop after the request pipeline completes
		/// (successfully, with an exception or cancelled) and before control returns to the server to finalize the response.
		/// Default is <c>false</c>, which leaves the request pipeline unchanged.
		/// </summary>
		/// <remarks>
		/// When a deeply nested chain of asynchronous calls completes, continuations normally run inline on the stack of the code
		/// that completed the innermost operation, so Kestrel's response finalization (for example flushing the response and TLS writes)
		/// can run on top of an already deep stack. Enabling this option makes that finalization start from a fresh thread pool work item.
		/// It costs one additional queued continuation per request, and does not affect writes performed while the application is still
		/// running (for example streamed responses or explicit flushes) or unbounded recursion.
		/// </remarks>
		public bool YieldBeforeResponseFinalization { get; set; }
	}
}
