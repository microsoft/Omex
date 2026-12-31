// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

internal sealed class TestFeatureManager : IExtendedFeatureManager
{
	public IAsyncEnumerable<string> FeatureNames { get; set; } = AsyncEnumerable.Empty<string>();

	public int FeatureNamesCallCount { get; private set; }

	public Dictionary<string, Task<bool>> FeatureResults { get; } = new(StringComparer.Ordinal);

	public Dictionary<(string Feature, Type ContextType, object? Context), bool> ContextualResults { get; } = [];

	public Dictionary<string, bool?> Overrides { get; } = new(StringComparer.Ordinal);

	public List<string> EnabledCalls { get; } = [];

	public List<(string Feature, Type ContextType, object? Context)> ContextualCalls { get; } = [];

	public IAsyncEnumerable<string> GetFeatureNamesAsync()
	{
		FeatureNamesCallCount++;
		return FeatureNames;
	}

	public Task<bool> IsEnabledAsync(string feature)
	{
		EnabledCalls.Add(feature);
		return FeatureResults.TryGetValue(feature, out Task<bool>? result) ? result : Task.FromResult(false);
	}

	public Task<bool> IsEnabledAsync<TContext>(string feature, TContext context)
	{
		var call = (feature, typeof(TContext), (object?)context);
		ContextualCalls.Add(call);
		return Task.FromResult(ContextualResults.TryGetValue(call, out bool result) && result);
	}

	public bool? GetOverride(string feature) => Overrides.GetValueOrDefault(feature);
}
