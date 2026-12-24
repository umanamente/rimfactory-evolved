using ProjectRimFactory.AnimalStation;

namespace ProjectRimFactory.AutoMachineTool;

public sealed class Building_ArmoredSlaughterhouse : Building_Slaughterhouse
{
    internal SlaughterEffect WindowEffect { get; private set; }

    protected override void CreateWorkingEffect()
    {
        base.CreateWorkingEffect();
        WindowEffect = Working == null ? SlaughterEffect.None : SlaughterEffects.Predict(Working);
    }
}
