//---------------------------------------------------------------------------
// <copyright file="GetBlobs.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Build.Framework;

namespace FireGiant.BuildTasks.AzureStorage
{
    public class GetBlobs : BaseStorageTask
    {
        /// <summary>
        /// Container names to search. Omit this input to search every container in the account.
        /// </summary>
        public ITaskItem[] Containers { get; set; }

        /// <summary>
        /// Virtual directory to list recursively in each container (for example, <c>builds/1.0</c>).
        /// Leave empty to list the entire container.
        /// </summary>
        public string Directory { get; set; }

        /// <summary>
        /// Blob URLs with container and path metadata.
        /// </summary>
        [Output]
        public ITaskItem[] Blobs { get; private set; }

        /// <inheritdoc />
        protected override Task<bool> ExecuteAsync(BlobServiceClient client)
        {
            var containerNames = this.Containers == null ? null :
                new HashSet<string>(this.Containers.Select(c => c.ItemSpec.ToLowerInvariant())
                                                   .Where(n => !String.IsNullOrEmpty(n)));

            var prefix = this.Directory?.Replace('\\', '/').Trim('/');
            prefix = String.IsNullOrEmpty(prefix) ? null : prefix + "/";

            var blobs = new List<ITaskItem>();

            foreach (var containerItem in client.GetBlobContainers(cancellationToken: this.CancellationToken))
            {
                if (containerNames != null && !containerNames.Contains(containerItem.Name))
                {
                    continue;
                }

                var container = client.GetBlobContainerClient(containerItem.Name);

                foreach (var blobItem in container.GetBlobs(BlobTraits.None, BlobStates.None, prefix, this.CancellationToken))
                {
                    var blob = container.GetBlobClient(blobItem.Name);
                    blobs.Add(new BlobTaskItem(blob.Uri, container.Name));
                }
            }

            this.Blobs = blobs.ToArray();
            return Task.FromResult(true);
        }
    }
}
