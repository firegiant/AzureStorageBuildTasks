//---------------------------------------------------------------------------
// <copyright file="GetContainers.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System.Collections.Generic;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Microsoft.Build.Framework;
using TaskItem = Microsoft.Build.Utilities.TaskItem;

namespace FireGiant.BuildTasks.AzureStorage
{
    /// <summary>
    /// Lists containers in an Azure storage account.
    /// </summary>
    public class GetContainers : BaseStorageTask
    {
        /// <summary>
        /// Container names.
        /// </summary>
        [Output]
        public ITaskItem[] Containers { get; private set; }

        /// <inheritdoc />
        protected override Task<bool> ExecuteAsync(BlobServiceClient client)
        {
            var containers = new List<ITaskItem>();

            foreach (var container in client.GetBlobContainers(cancellationToken: this.CancellationToken))
            {
                containers.Add(new TaskItem(container.Name));
            }

            this.Containers = containers.ToArray();
            return Task.FromResult(true);
        }
    }
}
