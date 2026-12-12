//---------------------------------------------------------------------------
// <copyright file="TestHelpers.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using Azure.Storage.Blobs;
using Xunit;

// Tests share an Azurite account and can delete each other's containers if run in parallel.
[assembly: CollectionBehavior(CollectionBehavior.CollectionPerAssembly)]

namespace FireGiant.BuildTasks.AzureStorage.Test
{
    public static class TestHelpers
    {
        public static string RootPath(string additional = null)
        {
            return Path.Combine(AppContext.BaseDirectory, additional ?? String.Empty);
        }

        public static void EnsureNoContainers()
        {
            var client = new BlobServiceClient("UseDevelopmentStorage=true");

            foreach (var container in client.GetBlobContainers().ToList())
            {
                client.DeleteBlobContainer(container.Name);
            }
        }

        public static void EnsureOneContainerAsManyBlobs(string containerName, params string[] blobNames)
        {
            EnsureNoContainers();

            var client = new BlobServiceClient("UseDevelopmentStorage=true");
            var container = client.CreateBlobContainer(containerName).Value;

            foreach (var name in blobNames)
            {
                container.UploadBlob(name, new BinaryData(new byte[] { 1, 2, 3, 4 }));
            }
        }
    }
}
