using DoenaSoft.AbstractionLayer.IOServices;
using NSubstitute;

namespace DoenaSoft.FileTransferManager;

internal static class TestDoubles
{
    public static IIOServices CreateIOServices()
    {
        var ioServices = Substitute.For<IIOServices>();

        ioServices.Path.Combine(Arg.Any<string[]>())
            .Returns(callInfo => System.IO.Path.Combine(callInfo.Arg<string[]>()));

        ioServices.GetFolder(Arg.Any<string>())
            .Returns(callInfo => CreateFolder(callInfo.Arg<string>()));

        return ioServices;
    }

    public static IFolderInfo CreateFolder(string fullName
        , bool exists = true)
    {
        var folder = Substitute.For<IFolderInfo>();

        folder.FullName.Returns(fullName);
        folder.Exists.Returns(exists);

        var rootName = System.IO.Path.GetPathRoot(fullName);

        var root = Substitute.For<IFolderInfo>();

        root.FullName.Returns(rootName);
        root.Name.Returns(rootName);

        folder.Root.Returns(root);

        var parentName = System.IO.Path.GetDirectoryName(fullName);

        if (parentName != null)
        {
            var parent = Substitute.For<IFolderInfo>();

            parent.FullName.Returns(parentName);

            folder.Parent.Returns(parent);
        }

        return folder;
    }

    public static IFileInfo CreateFile(IIOServices ioServices
        , string fullName
        , long length = 0
        , bool exists = true)
    {
        var file = Substitute.For<IFileInfo>();

        file.FullName.Returns(fullName);
        file.Name.Returns(System.IO.Path.GetFileName(fullName));
        file.Length.Returns(length);
        file.Exists.Returns(exists);
        file.IOServices.Returns(ioServices);

        var folder = CreateFolder(System.IO.Path.GetDirectoryName(fullName));

        file.Folder.Returns(folder);

        return file;
    }
}
