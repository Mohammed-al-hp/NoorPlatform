using FluentAssertions;
using NoorPlatform.Core.Entities;
using NoorPlatform.Infrastructure.Data;
using Xunit;

namespace NoorPlatform.Tests.Unit;

public class SettingsStoreTests
{
    [Fact]
    public void FromRows_ReadsValuesWrittenBySqlMigration()
    {
        // الصيغ التي ينتجها CONVERT في SQL Server عند نقل صف الإعدادات القديم
        var rows = new[]
        {
            new Setting { Key = "CenterName", Value = "مركز النور" },
            new Setting { Key = "ProgressThreshold9", Value = "6.2500000000000000e-001" },
            new Setting { Key = "DefaultMonthlyFee", Value = "50.00" },
            new Setting { Key = "EnableMatn", Value = "false" },
            new Setting { Key = "EnablePrayer", Value = "0" },
            new Setting { Key = "PointsHifzMemorization", Value = "45" }
        };

        var s = SettingsStore.FromRows(rows);

        s.CenterName.Should().Be("مركز النور");
        s.ProgressThreshold9.Should().Be(0.625);
        s.DefaultMonthlyFee.Should().Be(50m);
        s.EnableMatn.Should().BeFalse();
        s.EnablePrayer.Should().BeFalse();
        s.PointsHifzMemorization.Should().Be(45);
    }

    [Fact]
    public void FromRows_MissingOrInvalidKeys_KeepDefaults()
    {
        var s = SettingsStore.FromRows(new[] { new Setting { Key = "OralOpeningPenalty", Value = "abc" } });

        var defaults = new PlatformSettings();
        s.OralOpeningPenalty.Should().Be(defaults.OralOpeningPenalty);
        s.WeightHifz.Should().Be(defaults.WeightHifz);
        s.OtpChannel.Should().Be(defaults.OtpChannel);
    }

    [Fact]
    public void Keys_CoverEverySetting_ExceptUpdatedAt()
    {
        SettingsStore.Keys.Should().Contain(new[] { "CenterName", "OralHesitationPenalty", "EnableParentHome", "OtpChannel" });
        SettingsStore.Keys.Should().NotContain(nameof(PlatformSettings.UpdatedAt));
    }
}
