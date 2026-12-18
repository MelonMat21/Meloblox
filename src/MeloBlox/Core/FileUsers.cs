using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MeloBlox.Core;

/// <summary>Asks Windows which processes have a file open. Can be slow: never call it on the UI thread.</summary>
public static class FileUsers
{
    /// <summary>The process ids using <paramref name="path"/> (empty if none), or null when Windows won't say.</summary>
    public static IReadOnlyList<int>? Pids(string path)
    {
        using var file = CreateFile(path, FILE_READ_ATTRIBUTES, FileShare.ReadWrite | FileShare.Delete, 0, FileMode.Open, 0, 0);
        if (file.IsInvalid) return File.Exists(path) ? null : [];
        var answer = new IntPtr[256]; // the count, then the ids
        return NtQueryInformationFile(file, out _, answer, answer.Length * IntPtr.Size, FileProcessIdsUsingFileInformation) == 0
            ? answer.Skip(1).Take((int)answer[0]).Select(id => (int)id).ToList() : null;
    }

    const uint FILE_READ_ATTRIBUTES = 0x80;
    const int FileProcessIdsUsingFileInformation = 47;
    [StructLayout(LayoutKind.Sequential)] struct IO_STATUS_BLOCK { public IntPtr Status, Information; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFile(string name, uint access, FileShare share, IntPtr security, FileMode mode, uint flags, IntPtr template);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationFile(SafeFileHandle file, out IO_STATUS_BLOCK status, [Out] IntPtr[] info, int length, int infoClass);
}
