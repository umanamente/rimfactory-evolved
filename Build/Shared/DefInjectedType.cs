namespace RimFactory.Build;

// Known historical RimWorld catalog directory spellings. Preserve unknown type names.
internal static class DefInjectedType
{
    internal static string Canonical(string name) => name switch
    {
        "BodyDefs" => "BodyDef",
        "BodyPartDefs" => "BodyPartDef",
        "DesignationCategoryDefs" => "DesignationCategoryDef",
        "JobDefs" => "JobDef",
        "PawnKindDefs" => "PawnKindDef",
        "RecipeDefs" => "RecipeDef",
        "ResearchProjectDefs" => "ResearchProjectDef",
        "ResearchTabDefs" => "ResearchTabDef",
        "ScenarioDefs" => "ScenarioDef",
        "TerrainDefs" => "TerrainDef",
        "ThingCategoryDefs" => "ThingCategoryDef",
        "ThingDefs" => "ThingDef",
        "TraderKindDefs" => "TraderKindDef",
        "WorkGiverDefs" => "WorkGiverDef",
        _ => name
    };
}
