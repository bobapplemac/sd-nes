using System.Reflection;
using System.Runtime.Versioning;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace SDNES.Tests;

[TestClass]
public sealed class FoundationTests
{
    [TestMethod]
    public void PortableCoreLoadsAsANet10Library()
    {
        Assembly core = Assembly.Load("SDNES.Core");
        string? framework = core.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;

        Assert.AreEqual(".NETCoreApp,Version=v10.0", framework);
        Assert.IsNull(core.EntryPoint);
    }
}
