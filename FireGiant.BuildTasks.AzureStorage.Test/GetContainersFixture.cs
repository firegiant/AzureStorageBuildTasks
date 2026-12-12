//---------------------------------------------------------------------------
// <copyright file="GetContainersFixture.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Xunit;

namespace FireGiant.BuildTasks.AzureStorage.Test
{
    public class GetContainersFixture
    {
        [Fact]
        public void InvalidAccount()
        {
            var engine = new MockBuildEngine();
            var task = new GetContainers() { StorageAccount = "invalid", BuildEngine = engine };
            var result = task.Execute();

            Assert.False(result);
            Assert.Null(task.Containers);
            Assert.Single(engine.Errors);
        }

        [Fact]
        public void MissingAccount()
        {
            var engine = new MockBuildEngine();
            var task = new GetContainers() { BuildEngine = engine };
            var result = task.Execute();

            Assert.False(result);
            Assert.Single(engine.Errors);
        }

        [Fact]
        public void CanListContainers()
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test");

            var task = new GetContainers() { StorageEmulator = true, BuildEngine = new MockBuildEngine() };
            var result = task.Execute();

            Assert.True(result);
            Assert.Single(task.Containers);
            Assert.Equal("test", task.Containers[0].ItemSpec);
        }

        [Fact]
        public void CanListContainersWithConnectionString()
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test");

            var task = new GetContainers() { StorageConnectionString = "UseDevelopmentStorage=true", BuildEngine = new MockBuildEngine() };
            var result = task.Execute();

            Assert.True(result);
            Assert.Single(task.Containers);
        }

        [Fact]
        public void CanListContainersWithSasConnectionString()
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test");

            var sas = new BlobServiceClient("UseDevelopmentStorage=true").GenerateAccountSasUri(AccountSasPermissions.List, DateTimeOffset.UtcNow.AddMinutes(5), AccountSasResourceTypes.Service);
            var connectionString = $"BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;SharedAccessSignature={sas.Query.TrimStart('?')}";

            var task = new GetContainers() { StorageConnectionString = connectionString, BuildEngine = new MockBuildEngine() };
            var result = task.Execute();

            Assert.True(result);
            Assert.Single(task.Containers);
        }

        [Fact]
        public void BadConnectionStringLogsError()
        {
            var engine = new MockBuildEngine();
            var task = new GetContainers() { StorageConnectionString = "not a connection string", BuildEngine = engine };
            var result = task.Execute();

            Assert.False(result);
            Assert.Single(engine.Errors);
        }
    }
}
