//---------------------------------------------------------------------------
// <copyright file="BlobTaskItem.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Microsoft.Build.Framework;

namespace FireGiant.BuildTasks.AzureStorage
{
    /// <summary>
    /// MSBuild item whose identity is a blob URL and whose metadata describes its container and path.
    /// </summary>
    public class BlobTaskItem : MarshalByRefObject, ITaskItem
    {
        private Dictionary<string, string> metadata = new Dictionary<string, string>();

        /// <summary>
        /// Creates an item with metadata derived from the blob URL and container name.
        /// </summary>
        /// <param name="uri">Full URL to the blob in the Azure storage account.</param>
        /// <param name="container">Name of the blob's container.</param>
        public BlobTaskItem(Uri uri, string container)
        {
            var absolutePath = uri.AbsolutePath;
            var directory = Path.GetDirectoryName(absolutePath).Replace('\\', '/');
            var relativeTo = directory.StartsWith("/devstoreaccount1/") ? "/devstoreaccount1/" + container : "/" + container;

            this.ItemSpec = uri.AbsoluteUri;
            this.SetMetadata("Directory", directory);
            this.SetMetadata("RelativeDir", directory.Substring(relativeTo.Length).TrimStart('/'));
            this.SetMetadata("Extension", Path.GetExtension(absolutePath));
            this.SetMetadata("Filename", Path.GetFileNameWithoutExtension(absolutePath));
            this.SetMetadata("RootDir", uri.GetLeftPart(UriPartial.Authority));
            this.SetMetadata("Container", container);
        }

        public IDictionary CloneCustomMetadata()
        {
            return new Dictionary<string, string>(this.metadata);
        }

        public void CopyMetadataTo(ITaskItem destinationItem)
        {
            foreach (var data in this.metadata)
            {
                destinationItem.SetMetadata(data.Key, data.Value);
            }
        }

        public string GetMetadata(string metadataName)
        {
            return this.metadata.TryGetValue(metadataName, out var value) ? value : String.Empty;
        }

        public string ItemSpec { get; set; }

        public int MetadataCount
        {
            get { return this.metadata.Keys.Count; }
        }

        public ICollection MetadataNames
        {
            get { return this.metadata.Keys; }
        }

        public void RemoveMetadata(string metadataName)
        {
            this.metadata.Remove(metadataName);
        }

        public void SetMetadata(string metadataName, string metadataValue)
        {
            this.metadata[metadataName] = metadataValue;
        }
    }
}
