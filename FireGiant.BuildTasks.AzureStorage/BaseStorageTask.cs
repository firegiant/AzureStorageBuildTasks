//---------------------------------------------------------------------------
// <copyright file="BaseStorageTask.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Microsoft.Build.Framework;
using Task = Microsoft.Build.Utilities.Task;

namespace FireGiant.BuildTasks.AzureStorage
{
    public abstract class BaseStorageTask : Task, ICancelableTask
    {
        private const string DevelopmentStorageConnectionString = "UseDevelopmentStorage=true";

        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();

        /// <summary>
        /// Storage account name used with a shared key, SAS token, or Microsoft Entra ID.
        /// </summary>
        public string StorageAccount { get; set; }

        /// <summary>
        /// Shared access key for the Azure storage account.
        /// </summary>
        public string StorageAuthentication { get; set; }

        /// <summary>
        /// Shared access signature (SAS) token for the Azure storage account.
        /// </summary>
        public string StorageSasToken { get; set; }

        /// <summary>
        /// Connection string used in place of the account name and credentials.
        /// <see cref="StorageEmulator"/> takes precedence.
        /// </summary>
        public string StorageConnectionString { get; set; }

        /// <summary>
        /// Enables Microsoft Entra ID authentication through <see cref="DefaultAzureCredential"/>
        /// when using an account name without a shared key or SAS token.
        /// </summary>
        public bool StorageUseAzureCredential { get; set; }

        /// <summary>
        /// Connects to the local Azurite emulator and overrides all other connection settings.
        /// </summary>
        public bool StorageEmulator { get; set; }

        /// <summary>
        /// Token that derived tasks can pass to Azure SDK calls to honor MSBuild cancellation.
        /// </summary>
        protected CancellationToken CancellationToken => this.cancellation.Token;

        /// <inheritdoc />
        public void Cancel() => this.cancellation.Cancel();

        /// <inheritdoc />
        public sealed override bool Execute()
        {
            if (!this.TryConnect(out var client))
            {
                return false;
            }

            try
            {
                return this.ExecuteAsync(client).GetAwaiter().GetResult() && !this.Log.HasLoggedErrors;
            }
            catch (OperationCanceledException) when (this.CancellationToken.IsCancellationRequested)
            {
                this.Log.LogWarning("{0} was canceled.", this.GetType().Name);
                return false;
            }
            catch (RequestFailedException e)
            {
                this.Log.LogError("Azure storage request failed ({0}{1}): {2}", e.Status, String.IsNullOrEmpty(e.ErrorCode) ? String.Empty : " " + e.ErrorCode, e.Message);
                return false;
            }
            catch (AuthenticationFailedException e)
            {
                this.Log.LogError("Azure authentication failed: {0}", e.Message);
                return false;
            }
        }

        /// <summary>
        /// Executes the task against the connected storage account.
        /// </summary>
        /// <param name="client">Client configured for the storage account's blob service.</param>
        /// <returns>True on success. The caller also checks for logged errors.</returns>
        protected abstract Task<bool> ExecuteAsync(BlobServiceClient client);

        /// <summary>
        /// Creates a blob service client from the task's connection settings.
        /// </summary>
        /// <param name="client">The configured client, or null if configuration fails.</param>
        /// <returns>True if the client was created. Configuration failures are logged.</returns>
        protected bool TryConnect(out BlobServiceClient client)
        {
            client = null;

            try
            {
                if (this.StorageEmulator)
                {
                    client = new BlobServiceClient(DevelopmentStorageConnectionString);
                }
                else if (!String.IsNullOrEmpty(this.StorageConnectionString))
                {
                    client = new BlobServiceClient(this.StorageConnectionString);
                }
                else if (String.IsNullOrEmpty(this.StorageAccount))
                {
                    this.Log.LogError("A storage account name, connection string or the storage emulator must be specified.");
                }
                else
                {
                    var serviceUri = new Uri($"https://{this.StorageAccount}.blob.core.windows.net");

                    if (!String.IsNullOrEmpty(this.StorageAuthentication))
                    {
                        client = new BlobServiceClient(serviceUri, new StorageSharedKeyCredential(this.StorageAccount, this.StorageAuthentication));
                    }
                    else if (!String.IsNullOrEmpty(this.StorageSasToken))
                    {
                        client = new BlobServiceClient(serviceUri, new AzureSasCredential(this.StorageSasToken.TrimStart('?')));
                    }
                    else if (this.StorageUseAzureCredential)
                    {
                        client = new BlobServiceClient(serviceUri, new DefaultAzureCredential());
                    }
                    else
                    {
                        this.Log.LogError("No authentication provided for storage account: {0}. Specify a shared key, SAS token, connection string or enable Azure credential authentication.", this.StorageAccount);
                    }
                }
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is UriFormatException)
            {
                this.Log.LogError("Invalid storage connection information: {0}", e.Message);
                client = null;
            }

            return client != null;
        }
    }
}
