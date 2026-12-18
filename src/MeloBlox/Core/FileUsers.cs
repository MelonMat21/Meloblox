using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace MeloBlox.Core;

/// <summary>Asks Windows (Restart Manager) which processes have a file open. Can take most of a second: never call it on the UI thread.</summary>
public static class FileUsers
{
    /// <summary>The process ids using <paramref name="path"/>; empty if none or Windows won't say.</summary>
    public static IReadOnlyList<int> Pids(string path)
    {
        if (RmStartSession(out var session, 0, new StringBuilder(64)) != 0) return [];
        try
        {
            if (RmRegisterResources(session, 1, [path], 0, 0, 0, 0) != 0) return [];
            var count = 16u;
            var users = new RM_PROCESS_INFO[count];
            return RmGetList(session, out _, ref count, users, out _) == 0 ? users.Take((int)count).Select(u => u.Pid).ToList() : [];
        }
        finally { RmEndSession(session); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct RM_PROCESS_INFO
    {
        public int Pid;
        public FILETIME Started;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string AppName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string ServiceName;
        public int AppType;
        public uint AppStatus, SessionId;
        [MarshalAs(UnmanagedType.Bool)] public bool Restartable;
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint session, int flags, StringBuilder key);
    [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint session);
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint session, uint nFiles, string[] files, uint nApps, IntPtr apps, uint nServices, IntPtr services);
    [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint session, out uint needed, ref uint count, [In, Out] RM_PROCESS_INFO[] info, out uint reasons);
}
