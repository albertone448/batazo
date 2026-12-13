using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests;

public sealed class TeamCrestValidatorTests
{
    [Fact]
    public void Accepts_valid_png_jpeg_and_webp_magic_bytes()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];
        byte[] webp = [0x52, 0x49, 0x46, 0x46, 0x00, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50];

        Assert.Equal("image/png", TeamCrestValidator.Validate(png).Value);
        Assert.Equal("image/jpeg", TeamCrestValidator.Validate(jpeg).Value);
        Assert.Equal("image/webp", TeamCrestValidator.Validate(webp).Value);
    }

    [Fact]
    public void Rejects_empty_oversized_and_unsupported_formats()
    {
        Assert.Equal(TeamCrestValidator.Empty.Code, TeamCrestValidator.Validate([]).Error!.Code);

        var oversized = new byte[TeamCrest.MaxSizeBytes + 1];
        oversized[0] = 0x89;
        oversized[1] = 0x50;
        oversized[2] = 0x4E;
        oversized[3] = 0x47;
        oversized[4] = 0x0D;
        oversized[5] = 0x0A;
        oversized[6] = 0x1A;
        oversized[7] = 0x0A;
        Assert.Equal(TeamCrestValidator.TooLarge.Code, TeamCrestValidator.Validate(oversized).Error!.Code);

        byte[] svgBytes = "<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"u8.ToArray();
        Assert.Equal(TeamCrestValidator.UnsupportedFormat.Code, TeamCrestValidator.Validate(svgBytes).Error!.Code);
    }
}
