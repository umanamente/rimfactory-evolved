using Verse;

namespace ProjectRimFactory.Storage.Editables
{
    public enum CrateLid { None, Wood, Steel }

    public class DefModExtension_Crate : DefModExtension
    {
        public CrateLid chalkLid;
        public int limit = 10;
        public bool destroyContainsItems = false;
        public bool hideItems = false;
        public bool forbidPawnAccess = false;
        public bool hideRightClickMenus = false;
    }
}
