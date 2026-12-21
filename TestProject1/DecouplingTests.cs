using System.Reflection;

namespace DoenaSoft.FileTransferManager;

[TestClass]
public sealed class DecouplingTests
{
    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "System.Windows.Forms",
        "System.Drawing",
        "PresentationFramework",
        "PresentationCore",
        "WindowsBase",
        "DoenaSoft.AbstractionLayer.WinForms",
        "DoenaSoft.AbstractionLayer.WPF",
        "DoenaSoft.AbstractionLayer.IO.Default",
        "DoenaSoft.WindowsAPICodePack",
    ];

    [TestMethod]
    public void LogicAssembly_DoesNotReferenceAnyUiFramework()
    {
        var logicAssembly = typeof(MainWindowController).Assembly;

        var uiReferences = logicAssembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => ForbiddenAssemblyPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.IsEmpty(uiReferences, $"FileTransferLib references UI assemblies: {string.Join(", ", uiReferences)}");
    }

    [TestMethod]
    public void LogicAssembly_DoesNotExposeUiFrameworkTypes()
    {
        var logicAssembly = typeof(MainWindowController).Assembly;

        var offenders = new List<string>();

        foreach (var type in logicAssembly.GetExportedTypes())
        {
            var members = type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

            foreach (var member in members)
            {
                foreach (var usedType in GetUsedTypes(member))
                {
                    if (IsUiType(usedType))
                    {
                        offenders.Add($"{type.Name}.{member.Name} uses {usedType.FullName}");
                    }
                }
            }
        }

        Assert.IsEmpty(offenders, string.Join(Environment.NewLine, offenders));
    }

    [TestMethod]
    public void TestProject_ReferencesOnlyTheLogicAssembly()
    {
        var references = typeof(DecouplingTests).Assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToList();

        Assert.Contains("FileTransferLib", references);
        Assert.DoesNotContain("FileTransferManager", references);

        foreach (var prefix in ForbiddenAssemblyPrefixes)
        {
            Assert.IsFalse(references.Any(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)), $"Test project references {prefix}");
        }
    }

    private static IEnumerable<Type> GetUsedTypes(MemberInfo member)
    {
        switch (member)
        {
            case MethodBase method:
            {
                foreach (var parameter in method.GetParameters())
                {
                    yield return parameter.ParameterType;
                }

                if (method is MethodInfo methodInfo)
                {
                    yield return methodInfo.ReturnType;
                }

                break;
            }
            case PropertyInfo property:
            {
                yield return property.PropertyType;

                break;
            }
            case FieldInfo field:
            {
                yield return field.FieldType;

                break;
            }
            case EventInfo eventInfo:
            {
                yield return eventInfo.EventHandlerType;

                break;
            }
        }
    }

    private static bool IsUiType(Type type)
    {
        var assemblyName = (type.HasElementType ? type.GetElementType() : type).Assembly.GetName().Name;

        var isUi = ForbiddenAssemblyPrefixes.Any(prefix => assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        return isUi;
    }
}
