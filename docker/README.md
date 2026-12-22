# Docker


## Overview
These Dockerfiles enable executing Azure-PowerShell cmdlets in a container for the supported OS.

## Configuration
This image requires Docker 17.05 or newer.

It is also expected that you are able to run Docker without `sudo`.
Please follow [Docker's official instructions][install] to install `docker` correctly.

[install]: https://docs.docker.com/engine/installation/


## Release

The release containers use .NET 10 SDK images with PowerShell 7 and then install the current Az package. The supported distributions are Alpine 3.24, Azure Linux 3.0 (amd64 and arm64), Debian 13, and Ubuntu 24.04.

Microsoft does not publish Debian-based .NET 10 images. The Debian 13 container installs the required native dependencies and copies the .NET SDK and PowerShell from the official Ubuntu 24.04 .NET 10 SDK image.

Azure PowerShell [release notes](https://learn.microsoft.com/en-us/powershell/azure/release-notes-azureps)

## Examples

### Download/Update the azure-powershell image

```sh
docker pull mcr.microsoft.com/azure-powershell
```

### Run azure-powershell container

- To run azure-powershell using a container in an interactive mode:

```sh
$ docker run -it mcr.microsoft.com/azure-powershell pwsh 
```

### Building image

Clone the azure-powershell repo, and in your local copy run the following commands:

```sh
$ dotnet msbuild /t:Build /p:Configuration=Release
$ dotnet msbuild /t:publish /p:Configuration=Release /p:NuGetKey=1234
$ dotnet msbuild /t:BuildImage /p:DockerImageName=mcr.microsoft.com/azure-powershell
$ docker images
```

### Remove image

```sh
docker rmi mcr.microsoft.com/azure-powershell
```

## Developing and Contributing

Please see the [Contribution Guide][] for general information about how to develop and contribute.

If you have any problems, please consult the [GitHub issues][].
If you do not see your problem captured, please file a [new issue][] and follow the provided template.

[Contribution Guide]: https://github.com/Azure/azure-powershell/blob/master/CONTRIBUTING.md
[GitHub issues]: https://github.com/Azure/azure-powershell/issues
[new issue]:https://aka.ms/azpsissue


## Legal and Licensing

Azure-PowerShell is licensed under the [Apache license][].

[Apache license]: https://github.com/Azure/azure-powershell/blob/master/LICENSE.txt


PowerShell is licensed under the [MIT license][].

[MIT license]: https://github.com/PowerShell/PowerShell/blob/master/LICENSE.txt

## [Code of Conduct][conduct-md]

This project has adopted the [Microsoft Open Source Code of Conduct][conduct-code].
For more information see the [Code of Conduct FAQ][conduct-FAQ] or contact [opencode@microsoft.com][conduct-email] with any additional questions or comments.

[conduct-code]: http://opensource.microsoft.com/codeofconduct/
[conduct-FAQ]: http://opensource.microsoft.com/codeofconduct/faq/
[conduct-email]: mailto:opencode@microsoft.com
