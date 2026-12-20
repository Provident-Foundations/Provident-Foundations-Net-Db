using System.Globalization;
using Provident.Foundations.WinForms.Shell;

namespace NetDb.Management.Studio.Test;

public sealed class FileShellInfoFormattingTests
{
    [Theory]
    [InlineData("en-US", -1L, "-1 bytes")]
    [InlineData("en-US", 0L, "0 bytes")]
    [InlineData("en-US", 1023L, "1023 bytes")]
    [InlineData("en-US", 1024L, "1.0 KB")]
    [InlineData("en-US", 1536L, "1.5 KB")]
    [InlineData("en-US", 1048575L, "1,023.999 KB")]
    [InlineData("en-US", 1048576L, "1.0 MB")]
    [InlineData("en-US", 1572864L, "1.5 MB")]
    [InlineData("fr-FR", 1023L, "1023 bytes")]
    [InlineData("fr-FR", 1024L, "1,0 KB")]
    [InlineData("fr-FR", 1536L, "1,5 KB")]
    [InlineData("de-DE", 1048575L, "1.023,999 KB")]
    [InlineData("fr-FR", 1048576L, "1,0 MB")]
    [InlineData("fr-FR", 1572864L, "1,5 MB")]
    public void FormatFileSizeUsesCurrentCultureAndPreservesSizeBoundaries(
        string cultureName, long size, string expected)
    {
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            Assert.Equal(expected, FileShellInfo.FormatFileSize(size));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
