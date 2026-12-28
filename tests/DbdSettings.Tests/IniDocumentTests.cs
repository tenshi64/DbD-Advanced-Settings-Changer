using System.Text;
using DbdSettings.Core;

namespace DbdSettings.Tests;

public class IniDocumentTests
{
    [Theory]
    [InlineData("[a]\r\nx=1\r\n\r\n; note\r\ny=2")]
    [InlineData("[a]\nx=1\n\n\n")]
    [InlineData("")]
    public void Untouched_text_round_trips(string text) => Assert.Equal(text, IniDocument.Parse(text).ToString());

    [Fact]
    public void Replace_matches_the_whole_key()
    {
        var ini = IniDocument.Parse("Language=en\nAudioLanguage=pl");
        Assert.True(ini.Replace("Language", "tr"));
        Assert.Equal("Language=tr\nAudioLanguage=pl", ini.ToString());
    }

    [Fact]
    public void Replace_leaves_missing_keys_out()
    {
        var ini = IniDocument.Parse("a=1");
        Assert.False(ini.Replace("b", "2"));
        Assert.Equal("a=1", ini.ToString());
    }

    [Fact]
    public void Set_adds_to_an_existing_section_before_its_trailing_blank_line()
    {
        var ini = IniDocument.Parse("[one]\na=1\n\n[two]\nb=2");
        ini.Set("ONE", "c", "3");
        Assert.Equal("[one]\na=1\nc=3\n\n[two]\nb=2", ini.ToString());
    }

    [Fact]
    public void Sections_with_content_are_kept()
    {
        var ini = IniDocument.Parse("[one]\na=1\n[two]\nb=2");
        ini.Remove("a");
        ini.RemoveSectionIfEmpty("one");
        ini.RemoveSectionIfEmpty("two");
        Assert.Equal("[two]\nb=2", ini.ToString());
    }

    [Fact]
    public void Utf16_files_stay_utf16()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "Name=Ўзбек", Encoding.Unicode);
            var ini = IniDocument.Load(path);
            Assert.Equal("Ўзбек", ini.Get("name"));
            SafeFile.Save(path, ini);
            Assert.Equal([0xFF, 0xFE], File.ReadAllBytes(path)[..2]);
            Assert.Equal("Name=Ўзбек", File.ReadAllText(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
