//---------------------------------------------------------------------------
// <copyright file="GetBlobsFixture.cs" company="FireGiant">
//   Copyright (c) 2014, FireGiant.
//   This software is released under BSD License.
//   The license and further copyright text can be found in the file
//   LICENSE.txt at the root directory of the distribution.
// </copyright>
//---------------------------------------------------------------------------

using System;
using System.Linq;
using Xunit;

namespace FireGiant.BuildTasks.AzureStorage.Test
{
    public class GetBlobsFixture
    {
        [Fact]
        public void CanListBlobs()
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test", "testblob.data");

            var task = new GetBlobs() { StorageEmulator = true, BuildEngine = new MockBuildEngine() };
            var result = task.Execute();

            Assert.True(result);
            Assert.Single(task.Blobs);

            var blob = task.Blobs[0];
            AssertExtensions.EndsWith("test/testblob.data", blob.ItemSpec);
            Assert.Equal(".data", blob.GetMetadata("Extension"));
            Assert.Equal("testblob", blob.GetMetadata("Filename"));
            Assert.Equal("/devstoreaccount1/test", blob.GetMetadata("Directory"));
            Assert.Equal(String.Empty, blob.GetMetadata("RelativeDir"));
            Assert.Equal("test", blob.GetMetadata("Container"));
        }

        [Theory]
        [InlineData("a/b")]
        [InlineData(@"a\b\")]
        [InlineData("/a/b/")]
        public void CanListBlobsInDirectory(string directory)
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test", "root.txt", "a/one.txt", "a/b/two.txt", "a/b/c/three.txt", "a/bc/four.txt");

            var task = new GetBlobs() { Directory = directory, StorageEmulator = true, BuildEngine = new MockBuildEngine() };
            var result = task.Execute();

            Assert.True(result);
            Assert.Collection(task.Blobs.Select(b => b.ItemSpec).OrderBy(s => s),
                s => AssertExtensions.EndsWith("/test/a/b/c/three.txt", s),
                s => AssertExtensions.EndsWith("/test/a/b/two.txt", s));

            var two = task.Blobs.Single(b => b.ItemSpec.EndsWith("two.txt"));
            Assert.Equal("a/b", two.GetMetadata("RelativeDir"));
        }

        [Fact]
        public void EmptyDirectoryListsAllBlobs()
        {
            TestHelpers.EnsureOneContainerAsManyBlobs("test", "root.txt", "a/one.txt");

            var task = new GetBlobs() { Directory = "", StorageEmulator = true, BuildEngine = new MockBuildEngine() };

            Assert.True(task.Execute());
            Assert.Equal(2, task.Blobs.Length);
        }
    }
}
