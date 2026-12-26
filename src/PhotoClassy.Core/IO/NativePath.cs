using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PhotoClassy.Core.IO
{
    /// <summary>링크, 정션, 네트워크 드라이브처럼 문자열만으로는 알 수 없는 경로 정보를 확인한다.</summary>
    public static class NativePath
    {
        private const uint ReparseTagNameSurrogate = 0x20000000;
        private const uint FileShareAll = 0x7;
        private const uint OpenExisting = 3;
        private const uint FileFlagBackupSemantics = 0x02000000;

        private static bool IsWindows => Environment.OSVersion.Platform == PlatformID.Win32NT;

        /// <summary>
        /// 심볼릭 링크, 정션, subst/네트워크 드라이브를 따라간 실제 경로.
        /// 아직 없는 폴더는 존재하는 가장 가까운 상위 폴더까지만 따라간다. 확인할 수 없으면 정규화한 경로를 돌려준다.
        /// </summary>
        public static string ResolveRealPath(string path)
        {
            var normalized = PathUtil.Normalize(path);
            try
            {
                var existing = normalized;
                var rest = string.Empty;
                while (!Directory.Exists(existing))
                {
                    var parent = Path.GetDirectoryName(existing);
                    if (string.IsNullOrEmpty(parent))
                        return normalized;
                    rest = rest.Length == 0
                        ? Path.GetFileName(existing)
                        : Path.Combine(Path.GetFileName(existing), rest);
                    existing = parent;
                }

                var real = IsWindows ? GetFinalPath(existing) : ResolveLinks(existing);
                if (string.IsNullOrEmpty(real))
                    return normalized;
                return PathUtil.Normalize(rest.Length == 0 ? real : Path.Combine(real, rest));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException
                                       || ex is NotSupportedException)
            {
                return normalized;
            }
        }

        /// <summary>
        /// 다른 위치를 가리키는 폴더(심볼릭 링크, 정션)이면 true.
        /// OneDrive 폴더도 ReparsePoint 속성을 갖지만 실제 내용이 있는 폴더이므로 false 이다.
        /// </summary>
        public static bool IsLinkFolder(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                    return false;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }

            // 종류를 알 수 없으면 순환 탐색을 피하기 위해 링크로 취급한다.
            return !IsWindows || !TryGetReparseTag(path, out var tag) || IsNameSurrogate(tag);
        }

        internal static bool IsNameSurrogate(uint reparseTag) => (reparseTag & ReparseTagNameSurrogate) != 0;

        private static bool TryGetReparseTag(string path, out uint tag)
        {
            tag = 0;
            var handle = FindFirstFile(ToExtendedPath(path), out var data);
            if (handle == new IntPtr(-1))
                return false;
            FindClose(handle);
            tag = data.Reserved0;
            return true;
        }

        private static string GetFinalPath(string path)
        {
            using (var handle = CreateFile(ToExtendedPath(path), 0, FileShareAll, IntPtr.Zero, OpenExisting,
                       FileFlagBackupSemantics, IntPtr.Zero))
            {
                if (handle.IsInvalid)
                    return null;

                var buffer = new StringBuilder(512);
                var length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
                if (length >= buffer.Capacity)
                {
                    buffer = new StringBuilder((int)length + 1);
                    length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, 0);
                }
                return length == 0 || length >= buffer.Capacity ? null : FromExtendedPath(buffer.ToString());
            }
        }

        internal static string ToExtendedPath(string path)
        {
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
                return path;
            return path.StartsWith(@"\\", StringComparison.Ordinal)
                ? @"\\?\UNC\" + path.Substring(2)
                : @"\\?\" + path;
        }

        internal static string FromExtendedPath(string path)
        {
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase))
                return @"\\" + path.Substring(8);
            return path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path.Substring(4) : path;
        }

        private static string ResolveLinks(string path)
        {
#if NET
            var current = Path.GetPathRoot(path);
            foreach (var part in path.Substring(current.Length)
                         .Split(new[] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, part);
                var target = Directory.ResolveLinkTarget(current, true);
                if (target != null)
                    current = target.FullName;
            }
            return current;
#else
            return path;
#endif
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FindData
        {
            public uint Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
            public uint FileSizeHigh;
            public uint FileSizeLow;

            /// <summary>ReparsePoint 속성이 있으면 재분석 태그.</summary>
            public uint Reserved0;
            public uint Reserved1;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string FileName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
            public string AlternateFileName;
        }

        [DllImport("kernel32.dll", EntryPoint = "FindFirstFileW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr FindFirstFile(string fileName, out FindData data);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FindClose(IntPtr handle);

        [DllImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(string fileName, uint access, uint share, IntPtr security,
            uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint length, uint flags);
    }
}
