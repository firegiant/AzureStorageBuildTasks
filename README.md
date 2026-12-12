# FireGiant.BuildTasks.AzureStorage

A set of MSBuild tasks for working with Azure storage blobs. The primary use case is to upload files to Azure storage as part of the build process. Ideal for posting the build results for distribution via Azure.

For example, to upload `foo.txt` to the `bar` container you could use the following in a project file.

    <PropertyGroup>
      <StorageAccount>put-storage-account-name-here</StorageAccount>
      <StorageAuthentication>put-storage-authentication-key-here</StorageAuthentication>

      <UploadContainer>test-uploads</UploadContainer>
    </PropertyGroup>

    <ItemGroup>
      <UploadBlob Include="foo.txt" />
    </ItemGroup>

    <Target Name="AfterBuild"
            DependsOnTargets="UploadBlobs">
      <Message Importance="high" Text="Uploaded blobs: @(UploadedBlob) to container: %(Container)" />
    </Target>

## Requirements

Version 2.0 is built on the current Azure SDK (`Azure.Storage.Blobs`) and .NET 10. The tasks run in:

* `dotnet build` / `dotnet msbuild` with the .NET 10 SDK or newer.
* Visual Studio 2026 / `MSBuild.exe` 18 or newer, in SDK-style projects. MSBuild.exe runs the tasks in its out-of-process .NET task host.

Visual Studio 2022 and older are not supported by v2.0. Use v1.x there.

## Authentication

Every task accepts the following, checked in this order:

`$(StorageUseEmulator)` - set to true to use the local Azure storage emulator ([Azurite](https://github.com/Azure/Azurite)). All other connection settings are ignored. Only useful for testing purposes.

`$(StorageConnectionString)` - a full Azure storage connection string. Overrides `$(StorageAccount)` and the settings below.

`$(StorageAccount)` - name of the storage account, used with exactly one of:

* `$(StorageAuthentication)` - shared access key for the storage account.
* `$(StorageSasToken)` - shared access signature (SAS) token.
* `$(StorageUseAzureCredential)` - set to true to sign in with Microsoft Entra ID through [`DefaultAzureCredential`](https://learn.microsoft.com/dotnet/api/azure.identity.defaultazurecredential): environment variables, workload identity, managed identity, Azure CLI, Visual Studio and so on. The identity needs a data-plane role such as *Storage Blob Data Contributor*. This is the recommended choice for CI pipelines because no secret is stored in the build.

The task fails with an error if none of these is provided.

The `FireGiant.BuildTasks.AzureStorage.targets` provides the following ready-to-use targets in your own MSBuild projects.

## GetBlobs

Inputs:

Connection settings - see [Authentication](#authentication).

`@(Container)` - optional Azure storage containers to get blobs from. If no containers are provided, blobs from all containers in the storage account are returned.

`$(BlobDirectory)` - optional virtual directory within each container, such as `builds/1.0`. Only blobs in that directory and its subdirectories are returned. The storage service does the filtering, so this stays fast on large containers.

Outputs:

`@(Blob)` - full URL to blobs found in the storage account.

`%(Blob.Container)` - container of the found blob.

`%(Blob.Directory)` - directory (including the container name) of the found blob.

`%(Blob.Extension)` - extension (including dot) of the found blob.

`%(Blob.Filename)` - filename (without extension) of the found blob.

`%(Blob.Relative)` - directory (excluding the container name) of the found blob.

`%(Blob.RootDir)` - URL to the storage account.

## GetContainers

Inputs:

Connection settings - see [Authentication](#authentication).

Outputs:

`@(Container)` - full URL to container found in the storage account.

## DownloadBlobs

Inputs:

Connection settings - see [Authentication](#authentication).

`$(DownloadContainer)` - container to download blobs from.

`$(DownloadFolder)` - local path where blobs are downloaded to. If this is not provided, all `@(DownloadBlob)` items must have `%(LocalPath)` metadata that resolves to a full path.

`@(DownloadBlob)` - name, or full URL such as those output by `GetBlobs`, of blob in container to download. If no blobs are provided, all blobs in the container are downloaded.

`%(DownloadBlob.LocalPath)` - metadata on the `DownloadBlob` item to override where the blob is downloaded. By default, the name of the blob in the container is used.

Outputs:

`@(DownloadedBlob)` - path to each downloaded blob.

`%(DownloadedBlob.Blob)` - name in storage of the downloaded blob.

`%(DownloadedBlob.BlobUrl)` - full url in storage of the downloaded blob.

`%(DownloadedBlob.Container)` - container of the downloaded blob.

`%(DownloadedBlob.Directory)` - directory (including the container name) of the downloaded blob.

`%(DownloadedBlob.Extension)` - extension (including dot) of the downloaded blob.

`%(DownloadedBlob.Filename)` - filename (without extension) of the downloaded blob.

`%(DownloadedBlob.Relative)` - directory (excluding the container name) of the downloaded blob.

## UploadBlobs

Inputs:

Connection settings - see [Authentication](#authentication).

`$(UploadContainer)` - container to upload blobs into.

`$(MakeUploadContainerPublic)` - marks the container as public such that all uploaded blobs are visible to everyone. By default the container state is not updated. If the container does not exist, by default it will be created private unless this is true.

`@(UploadBlob)` - local path to blob to upload. By default the blob will be uploaded into the root of the container using the same filename and extension.

`%(UploadBlob.BlobName)` - metadata on the `UploadBlob` item to override the default name of the blob.

Outputs:

`@(UploadedBlob)` - full URL to each uploaded blob.

`%(UploadedBlob.Container)` - container of the found blob.

`%(UploadedBlob.Directory)` - directory (including the container name) of the found blob.

`%(UploadedBlob.Extension)` - extension (including dot) of the found blob.

`%(UploadedBlob.Filename)` - filename (without extension) of the found blob.

`%(UploadedBlob.Relative)` - directory (excluding the container name) of the found blob.

`%(UploadedBlob.RootDir)` - URL to the storage account.

## Building and testing

    dotnet build
    npx -p azurite azurite-blob --inMemoryPersistence --skipApiVersionCheck   # in another terminal
    dotnet test --project FireGiant.BuildTasks.AzureStorage.Test
    dotnet pack FireGiant.BuildTasks.AzureStorage -c Release

`FireGiant.BuildTasks.AzureStorage.Test/integration.msbuild` exercises the packed targets with a real MSBuild; see the comment at its top.
