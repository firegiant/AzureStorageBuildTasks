//---------------------------------------------------------------------------
// <copyright file="UploadBlobs.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Build.Framework;

namespace FireGiant.BuildTasks.AzureStorage
{
    /// <summary>
    /// Uploads local files to a blob container, overwriting existing blobs with the same names.
    /// </summary>
    public class UploadBlobs : BaseStorageTask
    {
        /// <summary>
        /// Local file paths. Set <c>BlobName</c> metadata to override the default file name.
        /// </summary>
        [Required]
        public ITaskItem[] Blobs { get; set; }

        /// <summary>
        /// Destination container. The task creates it if needed.
        /// </summary>
        [Required]
        public string Container { get; set; }

        /// <summary>
        /// Enables anonymous read access to blobs. When false, the task leaves the access policy as is.
        /// </summary>
        public bool Public { get; set; }

        /// <summary>
        /// Uploaded blob URLs with container and path metadata.
        /// </summary>
        [Output]
        public ITaskItem[] Uploaded { get; set; }

        /// <inheritdoc />
        protected override async Task<bool> ExecuteAsync(BlobServiceClient client)
        {
            var container = client.GetBlobContainerClient(this.Container.ToLowerInvariant());
            await container.CreateIfNotExistsAsync(cancellationToken: this.CancellationToken).ConfigureAwait(false);

            if (this.Public)
            {
                await container.SetAccessPolicyAsync(PublicAccessType.Blob, cancellationToken: this.CancellationToken).ConfigureAwait(false);
            }

            var uploads = this.Blobs.Select(async blobItem =>
            {
                var blobName = blobItem.GetMetadata("BlobName");

                if (String.IsNullOrEmpty(blobName))
                {
                    blobName = Path.GetFileName(blobItem.ItemSpec);
                }

                blobName = blobName.ToLowerInvariant().Replace('\\', '/');

                var blob = container.GetBlobClient(blobName);
                await blob.UploadAsync(blobItem.ItemSpec, overwrite: true, cancellationToken: this.CancellationToken).ConfigureAwait(false);

                return (ITaskItem)new BlobTaskItem(blob.Uri, container.Name);
            }).ToList();

            this.Uploaded = await Task.WhenAll(uploads).ConfigureAwait(false);
            return true;
        }
    }
}
