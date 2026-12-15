// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Shouldly;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Microsoft.Build.Locator.Tests
{
    public class QueryInstancesTests
    {
        [Fact]
        public void DefaultInstanceTest()
        {
            VisualStudioInstance instance = MSBuildLocator.QueryVisualStudioInstances(VisualStudioInstanceQueryOptions.Default).FirstOrDefault();

            instance.ShouldNotBeNull();

#if NETCOREAPP
            instance.DiscoveryType.ShouldBe(DiscoveryType.DotNetSdk);
#else
            instance.DiscoveryType.ShouldNotBe(DiscoveryType.DotNetSdk);
#endif
        }

        [Theory]
        [InlineData(DiscoveryType.DeveloperConsole)]
        [InlineData(DiscoveryType.VisualStudioSetup)]
        public void VisualStudioInstancePathIsNormalized(DiscoveryType discoveryType)
        {
            string root = Path.Combine(Path.GetTempPath(), "VS", "..", "Enterprise") + Path.DirectorySeparatorChar;
            if (Path.DirectorySeparatorChar == '\\')
            {
                root = root.Replace(@"\VS\", "/VS/");
            }

            var instance = new VisualStudioInstance("DEVCONSOLE", root, new Version(17, 0), discoveryType);

            instance.VisualStudioRootPath.ShouldBe(Path.GetFullPath(root));
            instance.VisualStudioRootPath.ShouldNotContain("..");
            instance.MSBuildPath.ShouldBe(Path.Combine(Path.GetFullPath(root), "MSBuild", "Current", "Bin"));
            if (Path.DirectorySeparatorChar == '\\')
            {
                instance.MSBuildPath.ShouldNotContain("/");
            }
        }

#if NETCOREAPP
        [Fact]
        public void SdkInstancePathIsNormalized()
        {
            VisualStudioInstance discovered = MSBuildLocator.QueryVisualStudioInstances(new VisualStudioInstanceQueryOptions
            {
                DiscoveryTypes = DiscoveryType.DotNetSdk,
                AllowAllRuntimeVersions = true,
            }).First();

            string path = Path.Combine(discovered.MSBuildPath, "..", Path.GetFileName(discovered.MSBuildPath));
            if (OperatingSystem.IsWindows())
            {
                path = path.Replace('\\', '/');
            }

            VisualStudioInstance instance = DotNetSdkLocationHelper.GetInstance(path, allowQueryAllRuntimeVersions: true);

            instance.ShouldNotBeNull();
            instance.MSBuildPath.ShouldBe(Path.GetFullPath(path));
            instance.VisualStudioRootPath.ShouldBe(instance.MSBuildPath);
        }

        [Fact]
        public void GlobalJsonSdkRemainsFirst()
        {
            var options = new VisualStudioInstanceQueryOptions
            {
                DiscoveryTypes = DiscoveryType.DotNetSdk,
                AllowAllRuntimeVersions = true,
            };
            VisualStudioInstance selected = MSBuildLocator.QueryVisualStudioInstances(options).Last();
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(directory);

            try
            {
                File.WriteAllText(Path.Combine(directory, "global.json"),
                    $"{{\"sdk\":{{\"version\":\"{Path.GetFileName(selected.MSBuildPath)}\",\"rollForward\":\"disable\",\"allowPrerelease\":true}}}}");
                options.WorkingDirectory = directory;

                VisualStudioInstance[] instances = MSBuildLocator.QueryVisualStudioInstances(options).ToArray();

                instances.First().MSBuildPath.ShouldBe(selected.MSBuildPath);
                instances.Count(instance => instance.Version == selected.Version).ShouldBe(1);
                foreach (VisualStudioInstance instance in instances)
                {
                    instance.MSBuildPath.ShouldBe(Path.GetFullPath(instance.MSBuildPath));
                    instance.VisualStudioRootPath.ShouldBe(instance.MSBuildPath);
                }
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }
#endif
    }
}
