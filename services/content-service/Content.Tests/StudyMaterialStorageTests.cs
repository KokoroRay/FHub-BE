using System.Text;
using Content.Application.Validators.StudyMaterials;
using Content.Domain.Exceptions;
using Content.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Content.Tests;

public sealed class StudyMaterialStorageTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly LocalFileStorageService _storageService;

    public StudyMaterialStorageTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "fhub_storage_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FileStorage:BasePath"] = _tempDirectory
            })
            .Build();

        _storageService = new LocalFileStorageService(config);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            try { Directory.Delete(_tempDirectory, true); } catch { /* ignore */ }
        }
    }

    [Fact]
    public async Task Save_exists_read_and_delete_lifecycle()
    {
        var content = "Test document content for storage"u8.ToArray();
        using var saveStream = new MemoryStream(content);

        var (storageKey, size) = await _storageService.SaveFileAsync(saveStream, "test_file.pdf", CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(storageKey));
        Assert.Equal(content.Length, size);

        var exists = await _storageService.ExistsAsync(storageKey, CancellationToken.None);
        Assert.True(exists);

        {
            await using var readStream = await _storageService.OpenReadStreamAsync(storageKey, CancellationToken.None);
            using var ms = new MemoryStream();
            await readStream.CopyToAsync(ms);
            Assert.Equal(content, ms.ToArray());
        }

        await _storageService.DeleteFileAsync(storageKey, CancellationToken.None);
        var existsAfterDelete = await _storageService.ExistsAsync(storageKey, CancellationToken.None);
        Assert.False(existsAfterDelete);
    }

    [Theory]
    [InlineData("../../windows/system32/cmd.exe")]
    [InlineData("..\\..\\windows\\system32\\cmd.exe")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\sensitive\\data.txt")]
    public async Task Path_traversal_is_blocked(string maliciousKey)
    {
        await Assert.ThrowsAsync<StudyMaterialException>(() =>
            _storageService.OpenReadStreamAsync(maliciousKey, CancellationToken.None));

        await Assert.ThrowsAsync<StudyMaterialException>(() =>
            _storageService.ExistsAsync(maliciousKey, CancellationToken.None));
    }

    [Fact]
    public void Magic_bytes_verification_matrix()
    {
        // 1. PDF
        var pdfHeader = "%PDF-1.4"u8.ToArray();
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(pdfHeader, "test.pdf"));
        Assert.False(StudyMaterialTextRules.ValidateFileMagicBytes("NotAPdfFile"u8.ToArray(), "test.pdf"));

        // 2. ZIP / Office Open XML (DOCX, PPTX, XLSX)
        var zipHeader = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00 };
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(zipHeader, "test.docx"));
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(zipHeader, "test.pptx"));
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(zipHeader, "test.xlsx"));
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(zipHeader, "test.zip"));
        Assert.False(StudyMaterialTextRules.ValidateFileMagicBytes(pdfHeader, "test.docx"));

        // 3. OLE compound files (DOC, PPT, XLS)
        var oleHeader = new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(oleHeader, "test.doc"));
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(oleHeader, "test.ppt"));
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(oleHeader, "test.xls"));
        Assert.False(StudyMaterialTextRules.ValidateFileMagicBytes(oleHeader, "test.pdf"));

        // 4. Plain Text
        var textHeader = "Sample plain text note"u8.ToArray();
        Assert.True(StudyMaterialTextRules.ValidateFileMagicBytes(textHeader, "note.txt"));

        // Binary null byte in txt file should be rejected
        var binaryWithNull = new byte[] { 0x48, 0x65, 0x00, 0x6C, 0x6F };
        Assert.False(StudyMaterialTextRules.ValidateFileMagicBytes(binaryWithNull, "note.txt"));
    }
}
