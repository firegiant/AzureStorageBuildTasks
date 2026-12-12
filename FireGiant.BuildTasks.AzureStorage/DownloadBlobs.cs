//---------------------------------------------------------------------------
// <copyright file="DownloadBlobs.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Microsoft.Build.Framework;
using TaskItem = Microsoft.Build.Utilities.TaskItem;

namespace FireGiant.BuildTasks.AzureStorage
{
    /// <summary>
    /// Downloads blobs to local files.
    /// </summary>
    public class DownloadBlobs : BaseStorageTask
    {
        /// <summary>
        /// Blob names or full URLs, including URLs returned by <see cref="GetBlobs"/>.
        /// Omit this input to download the entire container.
        /// </summary>
        public ITaskItem[] Blobs { get; set; }

        [Required]
        public string Container { get; set; }

        /// <summary>
        /// Base folder for downloads. By default, each file path follows its blob name.
        /// Set the item's <c>LocalPath</c> metadata to override that path.
        /// </summary>
        public string Folder { get; set; }

        /// <summary>
        /// Local file paths with <c>Blob</c>, <c>BlobUrl</c>, and <c>Container</c> metadata.
        /// </summary>
        [Output]
        public ITaskItem[] Downloaded { get; set; }

        /// <inheritdoc />
        protected override async Task<bool> ExecuteAsync(BlobServiceClient client)
        {
            var specifiedBlobs = this.Blobs != null && this.Blobs.Length > 0;

            var container = client.GetBlobContainerClient(this.Container.ToLowerInvariant());

            if (!await container.ExistsAsync(this.CancellationToken).ConfigureAwait(false))
            {
                if (specifiedBlobs)
                {
                    this.Log.LogError("Cannot download blobs because container does not exist: {0}", container.Name);
                    return false;
                }

                this.Downloaded = Array.Empty<ITaskItem>();
                return true;
            }

            var requests = new List<(string BlobName, string LocalPath)>();

            if (specifiedBlobs)
            {
                foreach (var item in this.Blobs)
                {
                    requests.Add((GetBlobName(item.ItemSpec), item.GetMetadata("LocalPath")));
                }
            }
            else
            {
                foreach (var blobItem in container.GetBlobs(cancellationToken: this.CancellationToken))
                {
                    requests.Add((blobItem.Name, null));
                }
            }

            var downloads = requests.Select(async request =>
            {
                var fileName = String.IsNullOrEmpty(request.LocalPath) ? request.BlobName.Replace('/', Path.DirectorySeparatorChar) : request.LocalPath;

                var path = Path.Combine(this.Folder ?? String.Empty, fileName);

                var directory = Path.GetDirectoryName(path);
                if (!String.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var blob = container.GetBlobClient(request.BlobName);
                await blob.DownloadToAsync(path, this.CancellationToken).ConfigureAwait(false);

                return (ITaskItem)new TaskItem(path, new Dictionary<string, string>
                {
                    { "Blob", blob.Name },
                    { "BlobUrl", blob.Uri.AbsoluteUri },
                    { "Container", container.Name },
                });
            }).ToList();

            this.Downloaded = await Task.WhenAll(downloads).ConfigureAwait(false);
            return true;
        }

        private static string GetBlobName(string blob)
        {
            if (Uri.TryCreate(blob, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            {
                return new BlobUriBuilder(uri).BlobName;
            }

            return blob.Replace('\\', '/');
        }
    }
}
