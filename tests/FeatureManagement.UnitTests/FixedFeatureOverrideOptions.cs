// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT license.

namespace Microsoft.Omex.Extensions.FeatureManagement.UnitTests;

using System;
using Microsoft.Extensions.Options;

internal sealed class FixedFeatureOverrideOptions(FeatureOverrideSettings settings) : IOptionsMonitor<FeatureOverrideSettings>
{
	public FeatureOverrideSettings CurrentValue => settings;

	public FeatureOverrideSettings Get(string? name) => CurrentValue;

	public IDisposable? OnChange(Action<FeatureOverrideSettings, string?> listener) => null;
}
