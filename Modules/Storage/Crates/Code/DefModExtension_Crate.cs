using Verse;

namespace ProjectRimFactory.Storage.Editables
{
    public enum CrateLid { None, Wood, Steel }

    public class DefModExtension_Crate : DefModExtension
    {
        public CrateLid chalkLid;
        public int limit = 10;
        // Only for powered storage units. True waits for the answer of the player before a storage unit
        // that still holds something is deconstructed. False starts to unload it at once.
        public bool destroyContainsItems = false;
        public bool hideItems = false;
        public bool forbidPawnAccess = false;
        public bool hideRightClickMenus = false;
    }
}
