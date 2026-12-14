using System.Globalization;
using System.Windows.Media;
using FluentAssertions;
using Vk.Dbp.AccountModule.Converters;
using Xunit;

namespace Vk.Dbp.Tests.Unit.ViewModels;

public sealed class AlarmConfigConverterTests
{
    [Theory]
    [InlineData("Red", 255, 0, 0)]
    [InlineData("#22B8CF", 34, 184, 207)]
    [InlineData("not-a-color", 128, 128, 128)]
    [InlineData("", 128, 128, 128)]
    public void ColorConverter_UsesSafeBrush(string value, int red, int green, int blue)
    {
        var brush = (SolidColorBrush)new StringToColorConverter().Convert(value, typeof(Brush), null!, CultureInfo.InvariantCulture);
        brush.Color.Should().Be(Color.FromRgb((byte)red, (byte)green, (byte)blue));
        brush.IsFrozen.Should().BeTrue();
    }

    [Theory]
    [InlineData(0, "新增告警配置")]
    [InlineData(42, "编辑告警配置")]
    public void TitleConverter_DistinguishesNewAndExisting(int id, string title)
    {
        new IdToTitleConverter().Convert(id, typeof(string), null!, CultureInfo.InvariantCulture).Should().Be(title);
    }
}
