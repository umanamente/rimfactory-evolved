using ProjectRimFactory.AnimalStation;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class SlaughterEffectTests
{
    private const string Worker = "VEF.AnimalBehaviours.DeathActionWorker_";

    private sealed class DropProperties
    {
        public bool doExplosion;
        public float dropChance;
    }

    [Theory]
    [InlineData(0f, true, false, false, false)]
    [InlineData(.3f, false, true, false, false)]
    [InlineData(.3f, true, true, false, true)]
    [InlineData(1f, true, true, true, false)]
    public void MixedDropsKeepTheConfiguredOdds(float chance, bool explosive, bool drops, bool blast, bool possible)
    {
        var properties = new DropProperties { doExplosion = explosive, dropChance = chance };
        var flags = SlaughterEffects.ModWorker(Worker + "SpawnItemsAndFilth", properties);
        Assert.Equal(drops, flags.HasFlag(SlaughterEffect.Drops));
        Assert.Equal(blast, flags.HasFlag(SlaughterEffect.Blast));
        Assert.Equal(possible, flags.HasFlag(SlaughterEffect.ChanceBlast));
        Assert.False(flags.HasFlag(SlaughterEffect.Unknown));
    }

    [Fact]
    public void NewWorkersAndChangedPropertiesRequireWarnings()
    {
        Assert.Equal(SlaughterEffect.Unknown, SlaughterEffects.ModWorker("Other.DeathActionWorker_BigExplosion", null));
        Assert.Equal(SlaughterEffect.Unknown, SlaughterEffects.ModWorker(Worker + "SpawnItemsAndFilth", new object()));
        Assert.Equal(SlaughterEffect.Blast, SlaughterEffects.ModWorker(Worker + "ConfigurableExplosion", null));
        Assert.Equal(SlaughterEffect.Splits | SlaughterEffect.NoBody,
            SlaughterEffects.ModWorker(Worker + "DivideAndCreateFilth", null));
        Assert.Equal(SlaughterEffect.NoBody, SlaughterEffects.ModWorker(Worker + "VanishInsect", null));
        Assert.Equal(SlaughterEffect.Drops, SlaughterEffects.ModWorker(Worker + "DropOnDeath", null));
    }
}
