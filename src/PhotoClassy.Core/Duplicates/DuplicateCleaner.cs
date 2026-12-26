using System;
using System.Collections.Generic;
using System.IO;
using PhotoClassy.Core.IO;

namespace PhotoClassy.Core.Duplicates
{
    /// <summary>이번 작업에서 _Duplicates 로 보낸 파일과 그 원본.</summary>
    public class DuplicateFile
    {
        public DuplicateFile(string path, string originalPath)
        {
            Path = path;
            OriginalPath = originalPath;
        }

        public string Path { get; }

        public string OriginalPath { get; }
    }

    public static class DuplicateCleaner
    {
        public const string FolderName = "_Duplicates";

        public static string GetFolder(string targetFolder) => Path.Combine(targetFolder, FolderName);

        /// <summary>
        /// 지정한 중복 파일만 삭제하고, 그 결과 비게 된 폴더를 정리한다. 삭제한 파일 수를 돌려준다.
        /// _Duplicates 에 있던 다른 파일(이전 작업에서 보관한 파일)은 건드리지 않으며,
        /// 원본이 남아 있지 않은 파일은 유일한 사본일 수 있으므로 삭제하지 않는다.
        /// </summary>
        public static int Delete(string targetFolder, IEnumerable<DuplicateFile> files, out string error)
        {
            var deleted = 0;
            var failed = 0;
            var kept = 0;
            string lastError = null;
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                try
                {
                    if (!File.Exists(file.Path))
                        continue;
                    if (!File.Exists(file.OriginalPath))
                    {
                        kept++;
                        continue;
                    }

                    File.SetAttributes(file.Path, FileAttributes.Normal);
                    File.Delete(file.Path);
                    folders.Add(Path.GetDirectoryName(file.Path));
                    deleted++;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    failed++;
                    lastError = ex.Message;
                }
            }

            EmptyFolderCleaner.RemoveEmptyFolders(folders, new[] { targetFolder }, null);

            var messages = new List<string>();
            if (kept > 0)
                messages.Add($"원본을 찾을 수 없는 {kept}개 파일은 삭제하지 않고 보관했습니다.");
            if (failed > 0)
                messages.Add($"{failed}개 파일을 삭제하지 못했습니다. 마지막 오류: {lastError}");
            error = messages.Count == 0 ? null : string.Join(" ", messages);
            return deleted;
        }
    }
}
