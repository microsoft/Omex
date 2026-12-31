# Microsoft OMEX

This repository contains source code for shared components used by the
team, which is part of the Office organization, at Microsoft to build scalable and highly available distributed systems.

The code is released under the [MIT license](https://github.com/microsoft/Omex/blob/main/LICENSE).

The release NuGet packages are available for download from Nuget.org

    https://www.nuget.org/packages?q=omex

Additional source code from the OMEX team can be located at <https://github.com/microsoft/PR-Metrics>. This project is an Azure DevOps Extension and GitHub Action that augments PR titles with size and test coverage indicators.

### Projects in this repository

* [__Diagnostics.HealthChecks__](https://github.com/microsoft/Omex/tree/main/src/Diagnostics.HealthChecks) - This library offers a set of default composable classes to implement custom health checks implementing the .NET `IHealthCheck` interface.
* [__FeatureManagement__](https://github.com/microsoft/Omex/tree/main/src/FeatureManagement) - This library offers an expansion of the `Microsoft.FeatureManagement` library, providing additional filters and allowing for combination with an experimentation service.

Please contribute to this repository via [pull requests](https://github.com/Microsoft/Omex/pulls) against the __main__ branch.

[![Build Status](https://dev.azure.com/ms/Omex/_apis/build/status/Microsoft.Omex?branchName=main)](https://dev.azure.com/ms/Omex/_build/latest?definitionId=73&branchName=main)

## Building

To build the solution you will need

* The .NET 11 SDK specified in `global.json` or a newer compatible SDK
* The .NET 10 and .NET 11 runtimes to run the unit tests for both supported targets

Libraries and unit tests target .NET 11 and .NET 10, with .NET 11 listed first as
the default. The Abstractions package also retains its .NET Standard 2.0 target.
.NET 11 and .NET Standard assets use the .NET 11 package versions; .NET 10 assets
retain the .NET 10 package versions. .NET 9 is no longer supported.

Use an IDE that supports the SDK in `global.json`, or build with the .NET CLI:

    dotnet restore
    dotnet build

### Upgrading to a new .NET major version

Keep build/package upgrades separate from runtime optimizations. For the next
upgrade to .NET 12:

* Update `global.json` to a published .NET 12 SDK and set
  `LatestSupportedDotNetVersion` in `Directory.Build.props` to `net12.0`.
* Choose the still-supported fallback explicitly in
  `OldestSupportedDotNetVersion`; do not automatically replace it with the
  immediately preceding major. Preserve the Abstractions .NET Standard target.
* Update the latest group in `Directory.Packages.props` to published .NET 12
  package versions and keep the previous group aligned with the chosen fallback.
  Remove unsupported package groups and retain `PreserveMajor="true"`.
* Switch the default channel in `.github/scripts/Update-DotNetSdkVersions.ps1`
  from `STS` to `LTS` for .NET 12, including the helper default and parameter
  documentation. Check explicit channel overrides in package-update automation.
* Review CI SDK/runtime installation and build/test matrices for the new target
  and fallback. Update this guide and `.github/copilot-instructions.md`.
* Build and test both supported targets, pack the libraries, and inspect package
  framework assets and dependency groups, including .NET Standard.
* Coordinate downstream consumption in `dpg/OmexShared` with the OmexSDK owned
  by `dpg/OmexTools`. Verify any required SDK/package publication and versions
  before updating consumers; the SDK does not live in OmexShared.

## Contributing

This project welcomes contributions and suggestions.  Most contributions require you to agree to a
Contributor License Agreement (CLA) declaring that you have the right to, and actually do, grant us
the rights to use your contribution. For details, visit https://cla.microsoft.com.

When you submit a pull request, a CLA-bot will automatically determine whether you need to provide
a CLA and decorate the PR appropriately (e.g., label, comment). Simply follow the instructions
provided by the bot. You will only need to do this once across all repos using our CLA.

## Code of Conduct

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/).
For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or
contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.


## Coding Style
Please follow the pattern of what you already see in the code.

### Code Overview
The code is organized in different projects, each one having its own project file.
Each project produces a NuGet package.
All the projects are included in the main solution file in the root directory.
Please contribute to existing projects.
If you would like to create a new project, please discuss this with the Team first using GitHub issues.


## Documentation

All documentation is located in the `./doc` folder. If you would like to contribute to the documentation, please submit a pull request.

## Communicating with the Team
The easiest way to communicate with the team is via GitHub issues. Please file new issues, feature requests and suggestions.

# FAQ
## What is the difference between the main and release branches?
There are two types of NuGet packages that get built from the code in this repository:
* __Pre-release packages__: the pre-release packages are built after every change on the main branch
* __Release packages__: after a period of time when more changes are made to main, the Team creates release packages which are published to NuGet.org.
The release packages are built from the main branch. Public contributions are accepted only from the main branch.

## Where are the NuGet packages for the components in this repository available for download?
The pre-release NuGet packages which are built from the main branch and could be published on request to [Microsoft GitHub feed](https://github.com/orgs/microsoft/packages?repo_name=Omex):

    https://nuget.pkg.github.com/microsoft/index.json

The release packages are available for download from NuGet.org

    https://www.nuget.org/packages?q=omex



