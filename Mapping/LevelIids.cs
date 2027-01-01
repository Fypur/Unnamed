using System;

namespace Unnamed
{
    //iids so renaming or renumbering the levels doesn't break them
    public static class LevelIids
    {
        public static readonly Guid JetpackStart = Guid.Parse("f5b9fe20-8dc0-11ec-9bf6-9f30609cb04a"); //Lvl0
        public static readonly Guid SwingStart = Guid.Parse("045434e0-2a00-11ed-abbc-13e1b40eef4d"); //Lvl17
        public static readonly Guid BossStart = Guid.Parse("b1767830-ed50-11ed-bda8-033308489f7a"); //Lvl66

        public static readonly Guid BeforeBoss = Guid.Parse("18790070-ed50-11ed-9783-edea66013b46"); //Lvl67
        public static readonly Guid Ending = Guid.Parse("2048d5f0-1460-11ee-95f4-e5f9c33e429a"); //Lvl69

#if DEBUG
        public static readonly Guid DebugStart = BeforeBoss;
#endif
    }
}
