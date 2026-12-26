using PhotoClassy.Core.Duplicates;
using PhotoClassy.Core.Engine;
using PhotoClassy.Core.IO;
using PhotoClassy.Core.Operations;
using PhotoClassy.Core.Settings;
using PhotoClassy.Core.Validation;
using Xunit;

namespace PhotoClassy.Core.Tests;

/// <summary>사진 손실로 이어질 수 있는 상황의 회귀 테스트.</summary>
public class DataSafetyTests
{
    private static readonly DateTime Date = new(2024, 5, 6);

    private static ClassificationResult Move(TempDir dir, DuplicateDetector detector = null) =>
        new ClassificationEngine(duplicateDetector: detector, freeSpaceProvider: _ => long.MaxValue).Run(
            new AppSettings { SourceFolders = { dir.Combine("src") }, TargetFolder = dir.Combine("out") },
            null, null, CancellationToken.None);

    [Fact]
    public void DeletingDuplicates_KeepsFilesFromEarlierRuns()
    {
        using var dir = new TempDir();
        var old = dir.CreateFile("out/_Duplicates/2020/01/old.jpg", "kept earlier", Date);
        dir.CreateFile("src/a.jpg", "same", Date);
        dir.CreateFile("src/b.jpg", "same", Date);

        var result = Move(dir);
        var deleted = DuplicateCleaner.Delete(result.TargetFolder, result.DuplicateFiles, out var error);

        Assert.Null(error);
        Assert.Equal(1, deleted);
        Assert.True(File.Exists(old));
        Assert.True(File.Exists(dir.Combine("out", "2024", "05", "a.jpg")));
        Assert.False(Directory.Exists(dir.Combine("out", "_Duplicates", "2024")));
    }

    [Fact]
    public void DeletingDuplicates_RemovesEmptyDuplicatesFolder()
    {
        using var dir = new TempDir();
        dir.CreateFile("src/a.jpg", "same", Date);
        dir.CreateFile("src/b.jpg", "same", Date);

        var result = Move(dir);
        DuplicateCleaner.Delete(result.TargetFolder, result.DuplicateFiles, out _);

        Assert.False(Directory.Exists(dir.Combine("out", "_Duplicates")));
        Assert.True(Directory.Exists(dir.Combine("out")));
    }

    [Fact]
    public void DeletingDuplicates_KeepsFileWhenOriginalIsGone()
    {
        using var dir = new TempDir();
        var duplicate = dir.CreateFile("out/_Duplicates/2024/05/a.jpg", "only copy");

        var deleted = DuplicateCleaner.Delete(dir.Combine("out"),
            new[] { new DuplicateFile(duplicate, dir.Combine("out", "missing.jpg")) }, out var error);

        Assert.Equal(0, deleted);
        Assert.NotNull(error);
        Assert.True(File.Exists(duplicate));
    }

    [Fact]
    public void RecycleBin_IsIgnoredInSourceAndTarget()
    {
        using var dir = new TempDir();
        var inSource = dir.CreateFile("src/$RECYCLE.BIN/S-1/$R1.jpg", "deleted", Date);
        dir.CreateFile("out/$RECYCLE.BIN/S-1/$R2.jpg", "photo", Date);
        dir.CreateFile("src/a.jpg", "photo", Date);

        var result = Move(dir);

        Assert.Equal(1, result.Transferred);
        Assert.Equal(0, result.Duplicates);
        Assert.True(File.Exists(inSource));
        Assert.True(File.Exists(dir.Combine("out", "2024", "05", "a.jpg")));
    }

    [Fact]
    public void SameFolderThroughLink_FailsValidation()
    {
        using var dir = new TempDir();
        Directory.CreateDirectory(dir.Combine("real", "sub"));
        if (!TryCreateLink(dir.Combine("link"), dir.Combine("real")))
            return;

        Assert.False(Validate(dir.Combine("link"), dir.Combine("real")).IsValid);
        Assert.False(Validate(dir.Combine("real"), dir.Combine("link")).IsValid);
        Assert.False(Validate(dir.Combine("link", "sub"), dir.Combine("real")).IsValid);
        // 아직 없는 대상 폴더도 상위의 링크를 따라가 비교한다.
        Assert.False(Validate(dir.Combine("real"), dir.Combine("link", "new", "out")).IsValid);
        Assert.True(Validate(dir.Combine("link"), dir.Combine("out")).IsValid);
    }

    [Fact]
    public void LinkedSubfolder_IsStillSkipped()
    {
        using var dir = new TempDir();
        var outside = dir.CreateFile("outside/a.jpg", "x", Date);
        dir.CreateFile("src/b.jpg", "yy", Date);
        if (!TryCreateLink(dir.Combine("src", "link"), dir.Combine("outside")))
            return;

        Assert.Equal(1, Move(dir).Transferred);
        Assert.True(File.Exists(outside));
    }

    [Theory]
    [InlineData(0xA0000003u, true)]  // 정션/마운트 지점
    [InlineData(0xA000000Cu, true)]  // 심볼릭 링크
    [InlineData(0x9000001Au, false)] // OneDrive (클라우드 파일)
    [InlineData(0x9000701Au, false)] // OneDrive (클라우드 파일)
    public void OnlyLinkTagsAreTreatedAsLinks(uint tag, bool expected) =>
        Assert.Equal(expected, NativePath.IsNameSurrogate(tag));

    [Theory]
    [InlineData(@"C:\a", @"\\?\C:\a")]
    [InlineData(@"\\server\share", @"\\?\UNC\server\share")]
    public void ExtendedPath_RoundTrips(string path, string extended)
    {
        Assert.Equal(extended, NativePath.ToExtendedPath(path));
        Assert.Equal(path, NativePath.FromExtendedPath(extended));
    }

    [Fact]
    public void VerificationFailure_RemovesReadOnlyCopy()
    {
        using var dir = new TempDir();
        var src = dir.CreateFile("src/photo.jpg", "data");
        File.SetAttributes(src, FileAttributes.ReadOnly);
        var calls = 0;
        var service = new FileTransferService((_, _) => false, (_, _) => (calls++).ToString());

        var outcome = service.Transfer(src, dir.Combine("out"), dir.Path, FileOperation.Move, null, CancellationToken.None);

        Assert.False(outcome.Success);
        Assert.True(File.Exists(src));
        Assert.False(File.Exists(dir.Combine("out", "photo.jpg")));
        File.SetAttributes(src, FileAttributes.Normal);
    }

    [Fact]
    public void HashPermissionError_IsReported()
    {
        using var dir = new TempDir();
        dir.CreateFile("src/a.jpg", "one", Date);
        dir.CreateFile("src/b.jpg", "two", Date);

        var result = Move(dir, new DuplicateDetector((_, _) => throw new UnauthorizedAccessException("x")));

        Assert.Equal(2, result.Failed);
        Assert.True(result.HadPermissionErrors);
    }

    [Fact]
    public void SavingSettingsTwice_LeavesNoTempFile()
    {
        using var dir = new TempDir();
        var service = new SettingsService(dir.Combine("config.json"));
        service.Save(new AppSettings { TargetFolder = "one" });
        service.Save(new AppSettings { TargetFolder = "two" });

        Assert.Equal("two", service.Load().TargetFolder);
        Assert.Single(Directory.GetFiles(dir.Path));
    }

    [Fact]
    public void SavingSettings_KeepsFilePermissions()
    {
        if (OperatingSystem.IsWindows())
        {
            using var dir = new TempDir();
            var path = dir.CreateFile("config.json", "{}");
            Icacls(path, "/grant", "*S-1-5-32-545:(M)");
            new SettingsService(path).Save(new AppSettings { TargetFolder = "x" });
            // 상속 표시 (I) 없이 직접 준 권한이 남아 있어야 한다.
            Assert.Contains(":(M)", Icacls(path));
        }
    }

    private static string Icacls(params string[] args)
    {
        var info = new System.Diagnostics.ProcessStartInfo("icacls") { RedirectStandardOutput = true };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);
        using var process = System.Diagnostics.Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
        return output;
    }

    private static FolderValidationResult Validate(string source, string target) =>
        FolderValidator.Validate(new AppSettings { SourceFolders = { source }, TargetFolder = target });

    /// <summary>Windows 에서는 관리자/개발자 모드가 아니면 심볼릭 링크를 만들 수 없다.</summary>
    private static bool TryCreateLink(string path, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(path, target);
            return true;
        }
        catch (Exception ex) when (OperatingSystem.IsWindows() && (ex is IOException || ex is UnauthorizedAccessException))
        {
            return false;
        }
    }
}
